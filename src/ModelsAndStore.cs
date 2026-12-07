using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace DesktopCalendarTodo
{
    /// <summary>
    /// 功能1：周期性日常规律任务（每天 / 隔一天或每N天 / 工作日 / 周末 / 每周几 / 每月几号）
    /// 按日期独立记录“划去(已完成)”状态，划去不会删除规则或记录。
    /// </summary>
    public class RoutineRule
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Note { get; set; }
        public string Time { get; set; }                  // "" 或 "HH:mm"
        public int Priority { get; set; }                 // 0=普通, 1=重要, 2=紧急

        // 周期类型:
        // "daily"    = 每天
        // "interval" = 隔一天(IntervalDays=2) 或 每N天
        // "workdays" = 工作日(周一至周五)
        // "weekends" = 周末(周六、周日)
        // "weekly"   = 每周指定星期几 (WeekDays: 1=周一 .. 7=周日，可单选或多选)
        // "monthly"  = 每月指定几号 (MonthDay: 1..31)
        public string RuleType { get; set; }
        public int IntervalDays { get; set; }             // 2 = 隔一天(每2天), 3 = 每3天...
        public List<int> WeekDays { get; set; }           // 1..7 (周一..周日)
        public int MonthDay { get; set; }                 // 1..31
        public string StartDate { get; set; }             // "yyyy-MM-dd"
        public string EndDate { get; set; }               // "" = 长期有效, "yyyy-MM-dd" = 截止日期
        public int DurationDays { get; set; }             // 0 = 长期有效, >0 = 持续N天
        public bool Enabled { get; set; }

        public List<string> CompletedDates { get; set; }  // 已划去的日期列表 "yyyy-MM-dd"
        public List<string> SkippedDates { get; set; }    // 仅跳过某一天不显示
        public string LastRemindedDate { get; set; }
        public string CreatedAt { get; set; }

        public RoutineRule()
        {
            Id = Guid.NewGuid().ToString("N");
            Title = "";
            Note = "";
            Time = "";
            Priority = 0;
            RuleType = "daily";
            IntervalDays = 2;
            WeekDays = new List<int> { 1 };
            MonthDay = 1;
            StartDate = DateTime.Today.ToString("yyyy-MM-dd");
            EndDate = "";
            DurationDays = 0;
            Enabled = true;
            CompletedDates = new List<string>();
            SkippedDates = new List<string>();
            LastRemindedDate = "";
            CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }
    }

    /// <summary>
    /// 功能2：临时写入某某天要干的工作（单次指定日期任务）
    /// 做好了按按键划去（Completed=true，显示删除线保留在当天清单中，不等于删除）。
    /// </summary>
    public class TempTask
    {
        public string Id { get; set; }
        public string Date { get; set; }                  // 开始日期 "yyyy-MM-dd"
        public int DurationDays { get; set; }             // 持续天数（默认1=仅当天，>1=连续N天）
        public string Title { get; set; }
        public string Note { get; set; }
        public string Time { get; set; }                  // "" 或 "HH:mm" 或 "HH:mm-HH:mm"
        public int Priority { get; set; }                 // 0=普通, 1=重要, 2=紧急
        public bool Completed { get; set; }               // 单天任务完成标志（兼容保留）
        public List<string> CompletedDates { get; set; }  // 跨多天时按天独立划去 "yyyy-MM-dd"
        public string CompletedAt { get; set; }
        public string RemindedDate { get; set; }
        public string CreatedAt { get; set; }

        public TempTask()
        {
            Id = Guid.NewGuid().ToString("N");
            Date = DateTime.Today.ToString("yyyy-MM-dd");
            DurationDays = 1;
            Title = "";
            Note = "";
            Time = "";
            Priority = 0;
            Completed = false;
            CompletedDates = new List<string>();
            CompletedAt = "";
            RemindedDate = "";
            CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }
    }

    /// <summary>
    /// 某一天的统一展示行视图（合并当天的周期日常任务 + 当天的临时任务）
    /// </summary>
    public class DayChecklistEntry
    {
        public bool IsRoutine { get; set; }
        public RoutineRule Routine { get; set; }
        public TempTask Temp { get; set; }
        public DateTime TargetDate { get; set; }
        public string DateKey { get; set; }
        public string Title { get; set; }
        public string Note { get; set; }
        public string Time { get; set; }
        public int Priority { get; set; }
        public bool IsStruckOut { get; set; }             // 是否已划去
        public string BadgeText { get; set; }             // 如 "每天"、"隔一天"、"每周一"、"临时"
    }

    public static class RoutineEngine
    {
        public static int ToIsoWeekday(DayOfWeek dow)
        {
            return dow == DayOfWeek.Sunday ? 7 : (int)dow;
        }

        public static string WeekdayShortName(int isoDay)
        {
            switch (isoDay)
            {
                case 1: return "一";
                case 2: return "二";
                case 3: return "三";
                case 4: return "四";
                case 5: return "五";
                case 6: return "六";
                case 7: return "日";
                default: return "";
            }
        }

        public static bool MatchesDate(RoutineRule r, DateTime date)
        {
            if (r == null || !r.Enabled) return false;

            string dateStr = date.ToString("yyyy-MM-dd");
            if (r.SkippedDates != null && r.SkippedDates.Contains(dateStr))
            {
                return false;
            }

            DateTime startDt;
            if (!DateTime.TryParse(r.StartDate, out startDt))
            {
                startDt = DateTime.Today;
            }
            if (date.Date < startDt.Date)
            {
                return false;
            }
            if (!string.IsNullOrEmpty(r.EndDate))
            {
                DateTime endDt;
                if (DateTime.TryParse(r.EndDate, out endDt) && date.Date > endDt.Date)
                {
                    return false;
                }
            }
            else if (r.DurationDays > 0)
            {
                if (date.Date > startDt.Date.AddDays(r.DurationDays - 1))
                {
                    return false;
                }
            }

            string type = (r.RuleType ?? "daily").ToLowerInvariant();
            if (type == "daily")
            {
                return true;
            }
            if (type == "interval")
            {
                int step = Math.Max(2, r.IntervalDays);
                int diffDays = (date.Date - startDt.Date).Days;
                return diffDays >= 0 && (diffDays % step == 0);
            }
            if (type == "workdays")
            {
                int wd = ToIsoWeekday(date.DayOfWeek);
                return wd >= 1 && wd <= 5;
            }
            if (type == "weekends")
            {
                int wd = ToIsoWeekday(date.DayOfWeek);
                return wd == 6 || wd == 7;
            }
            if (type == "weekly")
            {
                if (r.WeekDays == null || r.WeekDays.Count == 0) return false;
                int wd = ToIsoWeekday(date.DayOfWeek);
                return r.WeekDays.Contains(wd);
            }
            if (type == "monthly")
            {
                int target = Math.Max(1, Math.Min(31, r.MonthDay));
                int daysInMonth = DateTime.DaysInMonth(date.Year, date.Month);
                int effectiveDay = Math.Min(target, daysInMonth);
                return date.Day == effectiveDay;
            }
            return false;
        }

        public static bool IsCompletedOn(RoutineRule r, string dateStr)
        {
            return r != null && r.CompletedDates != null && r.CompletedDates.Contains(dateStr);
        }

        public static void SetCompletedOn(RoutineRule r, string dateStr, bool completed)
        {
            if (r.CompletedDates == null)
            {
                r.CompletedDates = new List<string>();
            }
            if (completed)
            {
                if (!r.CompletedDates.Contains(dateStr))
                {
                    r.CompletedDates.Add(dateStr);
                }
            }
            else
            {
                r.CompletedDates.Remove(dateStr);
            }
        }

        public static string DescribeRule(RoutineRule r)
        {
            if (r == null) return "";
            string type = (r.RuleType ?? "daily").ToLowerInvariant();
            if (type == "daily") return "每天";
            if (type == "interval")
            {
                int step = Math.Max(2, r.IntervalDays);
                return step == 2 ? "隔一天" : string.Format("每{0}天", step);
            }
            if (type == "workdays") return "工作日";
            if (type == "weekends") return "周末";
            if (type == "weekly")
            {
                if (r.WeekDays == null || r.WeekDays.Count == 0) return "每周";
                var sorted = r.WeekDays.Distinct().OrderBy(x => x).ToList();
                if (sorted.Count == 1)
                {
                    return "每周" + WeekdayShortName(sorted[0]);
                }
                return "周" + string.Join("、", sorted.Select(WeekdayShortName));
            }
            if (type == "monthly")
            {
                return string.Format("每月{0}号", Math.Max(1, Math.Min(31, r.MonthDay)));
            }
            return "日常";
        }

        public static string GetStartHm(string timeStr)
        {
            if (string.IsNullOrWhiteSpace(timeStr)) return "";
            int dash = timeStr.IndexOf('-');
            string part = dash > 0 ? timeStr.Substring(0, dash).Trim() : timeStr.Trim();
            return part;
        }

        public static string DescribeDuration(RoutineRule r)
        {
            if (r == null) return "";
            if (r.DurationDays > 0)
            {
                return string.Format("共{0}天", r.DurationDays);
            }
            if (!string.IsNullOrEmpty(r.EndDate))
            {
                DateTime ed;
                if (DateTime.TryParse(r.EndDate, out ed))
                {
                    return string.Format("至{0:MM/dd}", ed);
                }
            }
            return "";
        }

        public static bool TempMatchesDate(TempTask t, DateTime date, out int dayIndex, out int totalDays)
        {
            dayIndex = 1;
            totalDays = 1;
            if (t == null || string.IsNullOrEmpty(t.Date)) return false;
            DateTime startDt;
            if (!DateTime.TryParse(t.Date, out startDt)) return false;

            totalDays = Math.Max(1, t.DurationDays);
            int diff = (date.Date - startDt.Date).Days;
            if (diff >= 0 && diff < totalDays)
            {
                dayIndex = diff + 1;
                return true;
            }
            return false;
        }

        public static DateTime GetTempEndDate(TempTask t)
        {
            DateTime startDt;
            if (!DateTime.TryParse(t.Date, out startDt)) startDt = DateTime.Today;
            int total = Math.Max(1, t.DurationDays);
            return startDt.Date.AddDays(total - 1);
        }

        public static bool IsTempCompletedOn(TempTask t, string dateStr)
        {
            if (t == null) return false;
            if (Math.Max(1, t.DurationDays) <= 1)
            {
                return t.Completed || (t.CompletedDates != null && t.CompletedDates.Contains(dateStr));
            }
            return t.CompletedDates != null && t.CompletedDates.Contains(dateStr);
        }

        public static void SetTempCompletedOn(TempTask t, string dateStr, bool completed)
        {
            if (t == null) return;
            if (t.CompletedDates == null) t.CompletedDates = new List<string>();
            if (completed)
            {
                if (!t.CompletedDates.Contains(dateStr)) t.CompletedDates.Add(dateStr);
                if (Math.Max(1, t.DurationDays) <= 1)
                {
                    t.Completed = true;
                    t.CompletedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                }
                else
                {
                    // 若全部天数均已划去，同步标记总 Completed=true
                    DateTime startDt;
                    if (DateTime.TryParse(t.Date, out startDt))
                    {
                        int total = Math.Max(1, t.DurationDays);
                        bool allDone = true;
                        for (int i = 0; i < total; i++)
                        {
                            if (!t.CompletedDates.Contains(startDt.AddDays(i).ToString("yyyy-MM-dd")))
                            {
                                allDone = false;
                                break;
                            }
                        }
                        t.Completed = allDone;
                    }
                }
            }
            else
            {
                t.CompletedDates.Remove(dateStr);
                t.Completed = false;
                if (Math.Max(1, t.DurationDays) <= 1) t.CompletedAt = "";
            }
        }

        public static List<DayChecklistEntry> GetEntriesForDate(AppData data, DateTime date)
        {
            string dateStr = date.ToString("yyyy-MM-dd");
            List<DayChecklistEntry> result = new List<DayChecklistEntry>();

            if (data.Routines != null)
            {
                foreach (RoutineRule r in data.Routines)
                {
                    if (MatchesDate(r, date))
                    {
                        string dur = DescribeDuration(r);
                        string ruleDesc = DescribeRule(r);
                        result.Add(new DayChecklistEntry
                        {
                            IsRoutine = true,
                            Routine = r,
                            TargetDate = date.Date,
                            DateKey = dateStr,
                            Title = r.Title,
                            Note = r.Note,
                            Time = r.Time,
                            Priority = r.Priority,
                            IsStruckOut = IsCompletedOn(r, dateStr),
                            BadgeText = string.IsNullOrEmpty(dur) ? ruleDesc : (ruleDesc + " · " + dur)
                        });
                    }
                }
            }

            if (data.TempTasks != null)
            {
                foreach (TempTask t in data.TempTasks)
                {
                    int dayIdx, totalDays;
                    if (TempMatchesDate(t, date, out dayIdx, out totalDays))
                    {
                        result.Add(new DayChecklistEntry
                        {
                            IsRoutine = false,
                            Temp = t,
                            TargetDate = date.Date,
                            DateKey = dateStr,
                            Title = t.Title,
                            Note = t.Note,
                            Time = t.Time,
                            Priority = t.Priority,
                            IsStruckOut = IsTempCompletedOn(t, dateStr),
                            BadgeText = totalDays > 1 ? string.Format("连续{0}天 ({1}/{0})", totalDays, dayIdx) : "临时"
                        });
                    }
                }
            }

            return result
                .OrderBy(e => e.IsStruckOut) // 未划去的排在前面，已划去的保留在下方带删除线
                .ThenByDescending(e => e.Priority)
                .ThenBy(e => string.IsNullOrEmpty(e.Time) ? "99:99" : e.Time)
                .ThenBy(e => e.IsRoutine ? 0 : 1)
                .ToList();
        }
    }

    public class AppSettings
    {
        public double WindowLeft { get; set; }
        public double WindowTop { get; set; }
        public double WindowWidth { get; set; }
        public double WindowHeight { get; set; }
        public double Opacity { get; set; }
        public bool DarkTheme { get; set; }
        public int PinMode { get; set; }                  // 0=桌面挂件(底层), 1=置顶浮窗, 2=普通窗口
        public bool LockedPosition { get; set; }
        public bool ClickThrough { get; set; }
        public bool CalendarCollapsed { get; set; }
        public bool TaskPanelExpanded { get; set; }
        public double ExpandedWidth { get; set; }
        public double CollapsedWidth { get; set; }

        public AppSettings()
        {
            WindowLeft = -99999;
            WindowTop = -99999;
            WindowWidth = 780;
            WindowHeight = 540;
            Opacity = 0.92;
            DarkTheme = false;
            PinMode = 0;
            LockedPosition = false;
            ClickThrough = false;
            CalendarCollapsed = false;
            TaskPanelExpanded = true;
            ExpandedWidth = 780;
            CollapsedWidth = 398;
        }
    }

    public class AppData
    {
        public AppSettings Settings { get; set; }
        public List<RoutineRule> Routines { get; set; }
        public List<TempTask> TempTasks { get; set; }

        public AppData()
        {
            Settings = new AppSettings();
            Routines = new List<RoutineRule>();
            TempTasks = new List<TempTask>();
        }
    }

    public static class DataStore
    {
        public static string BaseDir
        {
            get
            {
                string loc = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(loc))
                {
                    return Path.GetDirectoryName(loc);
                }
                return AppDomain.CurrentDomain.BaseDirectory;
            }
        }

        public static string DataDir
        {
            get
            {
                string dir = Path.Combine(BaseDir, "data");
                try
                {
                    if (!Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    return dir;
                }
                catch
                {
                    string fallback = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "DesktopCalendarTodo",
                        "data");
                    if (!Directory.Exists(fallback))
                    {
                        Directory.CreateDirectory(fallback);
                    }
                    return fallback;
                }
            }
        }

        public static string DataFilePath
        {
            get { return Path.Combine(DataDir, "calendar_data.json"); }
        }

        public static AppData Load()
        {
            string path = DataFilePath;
            string bakPath = path + ".bak";

            AppData data = TryReadFile(path);
            if (data == null && File.Exists(bakPath))
            {
                data = TryReadFile(bakPath);
            }

            if (data == null)
            {
                data = CreateInitialData();
                Save(data);
            }

            if (data.Settings == null) data.Settings = new AppSettings();
            if (data.Routines == null) data.Routines = new List<RoutineRule>();
            if (data.TempTasks == null) data.TempTasks = new List<TempTask>();

            foreach (RoutineRule r in data.Routines)
            {
                if (r.CompletedDates == null) r.CompletedDates = new List<string>();
                if (r.SkippedDates == null) r.SkippedDates = new List<string>();
                if (r.WeekDays == null) r.WeekDays = new List<int> { 1 };
                if (r.EndDate == null) r.EndDate = "";
            }
            foreach (TempTask t in data.TempTasks)
            {
                if (t.DurationDays < 1) t.DurationDays = 1;
                if (t.CompletedDates == null) t.CompletedDates = new List<string>();
                if (t.Completed && t.DurationDays == 1 && !string.IsNullOrEmpty(t.Date) && !t.CompletedDates.Contains(t.Date))
                {
                    t.CompletedDates.Add(t.Date);
                }
            }

            if (data.Settings.Opacity < 0.20 || data.Settings.Opacity > 1.0)
            {
                data.Settings.Opacity = 0.90;
            }
            if (data.Settings.ExpandedWidth < 680) data.Settings.ExpandedWidth = 780;
            if (data.Settings.CollapsedWidth < 395) data.Settings.CollapsedWidth = 398;
            if (data.Settings.WindowWidth < 360) data.Settings.WindowWidth = data.Settings.TaskPanelExpanded ? data.Settings.ExpandedWidth : data.Settings.CollapsedWidth;
            if (data.Settings.WindowHeight < 420) data.Settings.WindowHeight = 540;

            return data;
        }

        private static AppData TryReadFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json)) return null;
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = int.MaxValue;
                return serializer.Deserialize<AppData>(json);
            }
            catch
            {
                return null;
            }
        }

        public static void Save(AppData data)
        {
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = int.MaxValue;
                string rawJson = serializer.Serialize(data);
                string prettyJson = FormatJson(rawJson);

                string path = DataFilePath;
                string tmpPath = path + ".tmp";
                string bakPath = path + ".bak";

                File.WriteAllText(tmpPath, prettyJson, new UTF8Encoding(false));
                if (File.Exists(path))
                {
                    File.Copy(path, bakPath, true);
                }
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                File.Move(tmpPath, path);
            }
            catch
            {
            }
        }

        private static AppData CreateInitialData()
        {
            AppData data = new AppData();
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            string tomorrow = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd");

            // 示例日常规律任务（覆盖每天、工作日、隔一天、每周一）
            data.Routines.Add(new RoutineRule
            {
                Title = "示例：阅读一篇专业文献并做笔记（点击左侧[划去]试试）",
                RuleType = "workdays",
                StartDate = today,
                Priority = 1,
                Note = "工作日自动出现在清单中，每天独立划去，不会删除"
            });
            data.Routines.Add(new RoutineRule
            {
                Title = "示例：运动锻炼 30 分钟",
                RuleType = "interval",
                IntervalDays = 2,
                StartDate = today,
                Priority = 0,
                Note = "隔一天（每2天）自动排入日程"
            });
            data.Routines.Add(new RoutineRule
            {
                Title = "示例：整理本周实验进展 / 组会准备",
                RuleType = "weekly",
                WeekDays = new List<int> { 1 },
                StartDate = today,
                Priority = 1,
                Note = "每周一自动提醒"
            });

            // 示例临时某天任务
            data.TempTasks.Add(new TempTask
            {
                Date = today,
                Title = "示例临时任务：底部可快速切换【临时某天】或【周期日常】录入",
                Priority = 2,
                Note = "划去后文字保留删除线，不会丢失历史记录"
            });
            data.TempTasks.Add(new TempTask
            {
                Date = tomorrow,
                Title = "示例明日临时工作：在【将来任务】标签可总览所有未来安排",
                Priority = 0
            });

            return data;
        }

        public static void ExportMarkdown(AppData data, string targetFile)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# 日常任务清单导出");
            sb.AppendLine();
            sb.AppendLine("> 导出时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine();

            sb.AppendLine("## 一、固定日常规律任务");
            sb.AppendLine();
            if (data.Routines.Count == 0)
            {
                sb.AppendLine("- （暂无）");
            }
            else
            {
                foreach (var r in data.Routines)
                {
                    string status = r.Enabled ? "启用中" : "已暂停";
                    string time = string.IsNullOrEmpty(r.Time) ? "" : (" `" + r.Time + "`");
                    sb.AppendLine(string.Format("- **[{0}]** ({1}){2} {3}", RoutineEngine.DescribeRule(r), status, time, r.Title));
                }
            }
            sb.AppendLine();

            sb.AppendLine("## 二、各日期临时任务与记录");
            sb.AppendLine();
            var grouped = data.TempTasks
                .OrderByDescending(t => t.Date)
                .ThenBy(t => t.Completed)
                .GroupBy(t => t.Date);

            foreach (var g in grouped)
            {
                sb.AppendLine("### " + g.Key);
                foreach (var item in g)
                {
                    string check = item.Completed ? "[x]" : "[ ]";
                    string mark = item.Completed ? "~~" + item.Title + "~~" : item.Title;
                    string time = string.IsNullOrEmpty(item.Time) ? "" : (" `" + item.Time + "`");
                    sb.AppendLine(string.Format("- {0}{1} {2}", check, time, mark));
                }
                sb.AppendLine();
            }

            File.WriteAllText(targetFile, sb.ToString(), new UTF8Encoding(true));
        }

        private static string FormatJson(string json)
        {
            StringBuilder sb = new StringBuilder(json.Length * 2);
            int indent = 0;
            bool inQuotes = false;
            bool escaped = false;

            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (escaped)
                {
                    sb.Append(ch);
                    escaped = false;
                    continue;
                }
                if (ch == '\\' && inQuotes)
                {
                    sb.Append(ch);
                    escaped = true;
                    continue;
                }
                if (ch == '"')
                {
                    inQuotes = !inQuotes;
                    sb.Append(ch);
                    continue;
                }
                if (!inQuotes)
                {
                    if (ch == '{' || ch == '[')
                    {
                        sb.Append(ch);
                        sb.AppendLine();
                        indent++;
                        sb.Append(new string(' ', indent * 2));
                    }
                    else if (ch == '}' || ch == ']')
                    {
                        sb.AppendLine();
                        indent = Math.Max(0, indent - 1);
                        sb.Append(new string(' ', indent * 2));
                        sb.Append(ch);
                    }
                    else if (ch == ',')
                    {
                        sb.Append(ch);
                        sb.AppendLine();
                        sb.Append(new string(' ', indent * 2));
                    }
                    else if (ch == ':')
                    {
                        sb.Append(": ");
                    }
                    else
                    {
                        sb.Append(ch);
                    }
                }
                else
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }
    }
}

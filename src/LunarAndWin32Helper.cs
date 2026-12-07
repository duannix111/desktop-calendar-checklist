using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace DesktopCalendarTodo
{
    public static class LunarHelper
    {
        private static readonly ChineseLunisolarCalendar LunarCal = new ChineseLunisolarCalendar();

        private static readonly string[] TianGan = { "甲", "乙", "丙", "丁", "戊", "己", "庚", "辛", "壬", "癸" };
        private static readonly string[] DiZhi = { "子", "丑", "寅", "卯", "辰", "巳", "午", "未", "申", "酉", "戌", "亥" };
        private static readonly string[] ShengXiao = { "鼠", "牛", "虎", "兔", "龙", "蛇", "马", "羊", "猴", "鸡", "狗", "猪" };
        private static readonly string[] LunarMonths = { "正", "二", "三", "四", "五", "六", "七", "八", "九", "十", "冬", "腊" };
        private static readonly string[] LunarDays = {
            "初一", "初二", "初三", "初四", "初五", "初六", "初七", "初八", "初九", "初十",
            "十一", "十二", "十三", "十四", "十五", "十六", "十七", "十八", "十九", "二十",
            "廿一", "廿二", "廿三", "廿四", "廿五", "廿六", "廿七", "廿八", "廿九", "三十"
        };

        private static readonly string[] SolarTerms = {
            "小寒", "大寒", "立春", "雨水", "惊蛰", "春分",
            "清明", "谷雨", "立夏", "小满", "芒种", "夏至",
            "小暑", "大暑", "立秋", "处暑", "白露", "秋分",
            "寒露", "霜降", "立冬", "小雪", "大雪", "冬至"
        };

        // 20世纪/21世纪节气C值常量（21世纪2000-2099精确近似）
        private static readonly double[] Century21C = {
            5.4055, 20.12, 3.87, 18.73, 5.63, 20.646,
            4.81, 20.1, 5.52, 21.04, 5.678, 21.37,
            7.108, 22.83, 7.5, 23.13, 7.646, 23.042,
            8.318, 23.438, 7.438, 22.36, 7.18, 21.94
        };

        public static string GetCellSubText(DateTime date, out bool isSpecial)
        {
            isSpecial = false;
            if (date < LunarCal.MinSupportedDateTime || date > LunarCal.MaxSupportedDateTime)
            {
                return "";
            }

            int lYear = LunarCal.GetYear(date);
            int lMonthRaw = LunarCal.GetMonth(date);
            int lDay = LunarCal.GetDayOfMonth(date);
            int leapMonth = LunarCal.GetLeapMonth(lYear);

            bool isLeap = false;
            int lMonth = lMonthRaw;
            if (leapMonth > 0)
            {
                if (lMonthRaw == leapMonth)
                {
                    isLeap = true;
                    lMonth = lMonthRaw - 1;
                }
                else if (lMonthRaw > leapMonth)
                {
                    lMonth = lMonthRaw - 1;
                }
            }

            // 1. 农历重要节日
            if (!isLeap)
            {
                // 除夕判断：明天是正月初一
                DateTime nextDay = date.AddDays(1);
                if (nextDay <= LunarCal.MaxSupportedDateTime)
                {
                    int ny = LunarCal.GetYear(nextDay);
                    int nm = LunarCal.GetMonth(nextDay);
                    int nd = LunarCal.GetDayOfMonth(nextDay);
                    if (ny > lYear && nm == 1 && nd == 1)
                    {
                        isSpecial = true;
                        return "除夕";
                    }
                }

                if (lMonth == 1 && lDay == 1) { isSpecial = true; return "春节"; }
                if (lMonth == 1 && lDay == 15) { isSpecial = true; return "元宵"; }
                if (lMonth == 5 && lDay == 5) { isSpecial = true; return "端午"; }
                if (lMonth == 7 && lDay == 7) { isSpecial = true; return "七夕"; }
                if (lMonth == 8 && lDay == 15) { isSpecial = true; return "中秋"; }
                if (lMonth == 9 && lDay == 9) { isSpecial = true; return "重阳"; }
                if (lMonth == 12 && lDay == 8) { isSpecial = true; return "腊八"; }
            }

            // 2. 公历常见节日
            if (date.Month == 1 && date.Day == 1) { isSpecial = true; return "元旦"; }
            if (date.Month == 5 && date.Day == 1) { isSpecial = true; return "劳动节"; }
            if (date.Month == 6 && date.Day == 1) { isSpecial = true; return "儿童节"; }
            if (date.Month == 9 && date.Day == 10) { isSpecial = true; return "教师节"; }
            if (date.Month == 10 && date.Day == 1) { isSpecial = true; return "国庆节"; }

            // 3. 二十四节气
            string term = GetSolarTerm(date);
            if (!string.IsNullOrEmpty(term))
            {
                isSpecial = true;
                return term;
            }

            // 4. 初一显示月份，其余显示农历日
            if (lDay == 1)
            {
                int idx = Math.Max(0, Math.Min(11, lMonth - 1));
                return (isLeap ? "闰" : "") + LunarMonths[idx] + "月";
            }

            int dIdx = Math.Max(0, Math.Min(29, lDay - 1));
            return LunarDays[dIdx];
        }

        public static string GetFullLunarDescription(DateTime date)
        {
            if (date < LunarCal.MinSupportedDateTime || date > LunarCal.MaxSupportedDateTime)
            {
                return "";
            }

            int sexagenary = LunarCal.GetSexagenaryYear(date);
            int tg = LunarCal.GetCelestialStem(sexagenary) - 1;
            int dz = LunarCal.GetTerrestrialBranch(sexagenary) - 1;

            int lYear = LunarCal.GetYear(date);
            int lMonthRaw = LunarCal.GetMonth(date);
            int lDay = LunarCal.GetDayOfMonth(date);
            int leapMonth = LunarCal.GetLeapMonth(lYear);

            bool isLeap = false;
            int lMonth = lMonthRaw;
            if (leapMonth > 0)
            {
                if (lMonthRaw == leapMonth)
                {
                    isLeap = true;
                    lMonth = lMonthRaw - 1;
                }
                else if (lMonthRaw > leapMonth)
                {
                    lMonth = lMonthRaw - 1;
                }
            }

            string yearName = TianGan[tg] + DiZhi[dz] + ShengXiao[dz] + "年";
            string monthName = (isLeap ? "闰" : "") + LunarMonths[Math.Max(0, Math.Min(11, lMonth - 1))] + "月";
            string dayName = LunarDays[Math.Max(0, Math.Min(29, lDay - 1))];
            string term = GetSolarTerm(date);
            if (!string.IsNullOrEmpty(term))
            {
                return string.Format("农历 {0} {1}{2} · {3}", yearName, monthName, dayName, term);
            }
            return string.Format("农历 {0} {1}{2}", yearName, monthName, dayName);
        }

        public static string GetSolarTerm(DateTime date)
        {
            if (date.Year < 2000 || date.Year > 2099) return "";
            int y = date.Year % 100;
            int idx1 = (date.Month - 1) * 2;
            int idx2 = idx1 + 1;

            int day1 = CalcSolarTermDay(y, idx1);
            if (date.Day == day1) return SolarTerms[idx1];

            int day2 = CalcSolarTermDay(y, idx2);
            if (date.Day == day2) return SolarTerms[idx2];

            return "";
        }

        private static int CalcSolarTermDay(int y, int termIndex)
        {
            double c = Century21C[termIndex];
            int leapCount = (y - 1) / 4;
            if (termIndex == 0 || termIndex == 1 || termIndex == 2 || termIndex == 3)
            {
                leapCount = y / 4;
            }
            int day = (int)(y * 0.2422 + c) - leapCount;
            // 常见个别年份微调
            if (termIndex == 0 && y == 19) day -= 1;
            if (termIndex == 1 && y == 82) day += 1;
            if (termIndex == 3 && y == 26) day -= 1;
            if (termIndex == 5 && y == 84) day += 1;
            if (termIndex == 23 && y == 21) day -= 1;
            return day;
        }

        public static string GetChineseWeekday(DayOfWeek dow)
        {
            switch (dow)
            {
                case DayOfWeek.Monday: return "星期一";
                case DayOfWeek.Tuesday: return "星期二";
                case DayOfWeek.Wednesday: return "星期三";
                case DayOfWeek.Thursday: return "星期四";
                case DayOfWeek.Friday: return "星期五";
                case DayOfWeek.Saturday: return "星期六";
                default: return "星期日";
            }
        }
    }

    public static class Win32DesktopHelper
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;

        public const int WM_HOTKEY = 0x0312;
        public const int WM_WINDOWPOSCHANGING = 0x0046;
        public const int HOTKEY_ID_TOGGLE_LOCK = 9527;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint VK_L = 0x4C;

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPOS
        {
            public IntPtr hwnd;
            public IntPtr hwndInsertAfter;
            public int x;
            public int y;
            public int cx;
            public int cy;
            public uint flags;
        }

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public static void ApplyWindowMode(Window win, int pinMode, bool clickThrough)
        {
            IntPtr hwnd = new WindowInteropHelper(win).Handle;
            if (hwnd == IntPtr.Zero) return;

            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);

            // 桌面挂件模式(0)和置顶小挂件(1)隐藏Alt+Tab，普通窗口(2)显示在任务栏/Alt+Tab
            if (pinMode == 0 || pinMode == 1)
            {
                exStyle |= WS_EX_TOOLWINDOW;
            }
            else
            {
                exStyle &= ~WS_EX_TOOLWINDOW;
            }

            if (clickThrough)
            {
                exStyle |= WS_EX_TRANSPARENT;
            }
            else
            {
                exStyle &= ~WS_EX_TRANSPARENT;
            }

            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle);

            if (pinMode == 1)
            {
                win.Topmost = true;
                SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
            else if (pinMode == 0)
            {
                win.Topmost = false;
                SetWindowPos(hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
            else
            {
                win.Topmost = false;
                SetWindowPos(hwnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
        }

        public static void SendToDesktopBottom(Window win)
        {
            IntPtr hwnd = new WindowInteropHelper(win).Handle;
            if (hwnd == IntPtr.Zero) return;
            SetWindowPos(hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        public static void RegisterGlobalUnlockHotkey(Window win)
        {
            IntPtr hwnd = new WindowInteropHelper(win).Handle;
            if (hwnd == IntPtr.Zero) return;
            try
            {
                RegisterHotKey(hwnd, HOTKEY_ID_TOGGLE_LOCK, MOD_CONTROL | MOD_ALT, VK_L);
            }
            catch { }
        }

        public static void UnregisterGlobalUnlockHotkey(Window win)
        {
            IntPtr hwnd = new WindowInteropHelper(win).Handle;
            if (hwnd == IntPtr.Zero) return;
            try
            {
                UnregisterHotKey(hwnd, HOTKEY_ID_TOGGLE_LOCK);
            }
            catch { }
        }

        private const string RunRegPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRegName = "DesktopCalendarTodoWidget";

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AppRegName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetAutoStart(bool enable, string exePath)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegPath, true))
                {
                    if (key == null) return false;
                    if (enable)
                    {
                        key.SetValue(AppRegName, "\"" + exePath + "\"");
                    }
                    else
                    {
                        key.DeleteValue(AppRegName, false);
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}

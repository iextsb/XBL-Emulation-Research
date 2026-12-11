// FseBookmark.cs
// Copyright (c) Microsoft Corporation. All Rights Reserved.

using System;

using STF.common.config;
using STF.common.service;

namespace STF.common.fse
{
    public class FseBookmark
    {

        private int          _minutesFloor = 0;
        private const string _minutesFloorSetting = "MinutesFloor";

        private int          _minutesThreshold = 60;
        private const string _minutesThresholdSetting = "MinutesThreshold";

        private int          _hoursFloor = 0;
        private const string _hoursFloorSetting = "HoursFloor";

        private int          _hoursThreshold = 24;
        private const string _hoursThresholdSetting = "HoursThreshold";

        private int          _daysFloor = 0;
        private const string _daysFloorSetting = "DaysFloor";

        private int          _daysThreshold = 14;
        private const string _daysThresholdSetting = "DaysThreshold";

        // prefix for settings to allow for per service bookmark settings
        private string _prefix;

        public FseBookmark() : this("fse") {
        }

        public FseBookmark(string prefix)
        {
            _prefix = (string.IsNullOrEmpty(prefix) ? "fse" : prefix) + "_bookmark";
            Config.SettingChange += new SettingChangeEventHandler(SettingChange);
            Load();
        }

        public DateTime Adjust(DateTime bookmark)
        {
            bool daysAdjust = false;
            bool hoursAdjust = false;
            DateTime now = DateTime.UtcNow;

            try
            {
                // we always get rid of the seconds and milliseconds
                bookmark = bookmark.AddSeconds(-bookmark.Second);
                bookmark = bookmark.AddMilliseconds(-bookmark.Millisecond);

                //
                if (Math.Abs((bookmark -now).TotalMinutes) >= _minutesThreshold)
                {
                    if (Math.Abs((bookmark -now).TotalHours) >= _hoursThreshold)
                    {
                        hoursAdjust = true;
                        
                        if (Math.Abs((bookmark -now).TotalDays) >= _daysThreshold)
                        {
                            daysAdjust = true;
                        }
                    }

                    if (bookmark.Minute < _minutesFloor) bookmark = bookmark.AddHours(-1);
                    bookmark = bookmark.AddMinutes(_minutesFloor - bookmark.Minute);
                }

                if (hoursAdjust)
                {
                    if (bookmark.Hour < _hoursFloor) bookmark = bookmark.AddDays(-1);
                    bookmark = bookmark.AddHours(_hoursFloor - bookmark.Hour);
                }

                if (daysAdjust)
                {
                    if ((int)bookmark.DayOfWeek < _daysFloor) bookmark = bookmark.AddDays(-7);
                    bookmark = bookmark.AddDays(_daysFloor - (int)bookmark.DayOfWeek);
                }
            }
            catch (ArgumentOutOfRangeException aoore)
            {
                throw new ParameterException(HResult.XONLINE_E_FSE_PARAM_INVALID_VALUE, "Invalid value for parameter 'Bookmark'", aoore);
            }

            return bookmark;
        }


        public int CheckSetting(string setting, string value, int minimum, int maximum) {

            int result;

            if (int.TryParse(value, out result))
            {
                if (minimum <= result && result <= maximum) return result;

                throw new ConfigException(
                    HResult.XONLINE_E_FSE_BOOKMARK_INVALID_SETTING,
                    string.Format("Bookmark setting '{0}' is out of range [{1}-{2}]", setting, minimum, maximum)
                );
            }

            throw new ConfigException(
                HResult.XONLINE_E_FSE_BOOKMARK_INVALID_SETTING,
                string.Format("Bookmark setting '{0}' is not an integer", setting)
            );
        }

        
        public void UpdateSetting(string setting, string value)
        {
            // settings coming into here have the prefix on them
            // strip that off to normalize to the  known  values

            switch (setting.Substring(_prefix.Length))
            {
                case _minutesThresholdSetting:
                    _minutesThreshold = CheckSetting(setting, value, 0, int.MaxValue);
                    break;

                case _minutesFloorSetting:
                    _minutesFloor = CheckSetting(setting, value, 0, 59);
                    break;

                case _hoursThresholdSetting:
                    _hoursThreshold = CheckSetting(setting, value, 0, int.MaxValue);
                    break;

                case _hoursFloorSetting:
                    _hoursFloor = CheckSetting(setting, value, 0, 23);
                    break;

                case _daysThresholdSetting:
                    _daysThreshold = CheckSetting(setting, value, 0, int.MaxValue);
                    break;

                case _daysFloorSetting: // 0 = Sunday, ... 6 = Saturday
                    _daysFloor = CheckSetting(setting, value, 0, 6);
                    break;
            }
        }

       // event handler after changes to t_settings or t_setting_overrides
        public void SettingChange(object sender, SettingChangeEventArgs eventArgs)
        {
            if (!eventArgs.Setting.StartsWith(_prefix)) return;
            UpdateSetting(eventArgs.Setting, eventArgs.ValueNew);
        }

        private string[] _settings = {
            _minutesFloorSetting, _minutesThresholdSetting,
            _hoursFloorSetting,   _hoursThresholdSetting,
            _daysFloorSetting,    _daysThresholdSetting
        };

        private void Load()
        {
            foreach (string setting in _settings) {
                try {
                    // update and config expects settings to be prefixed.
                    UpdateSetting(_prefix + setting, Config.GetSetting(_prefix + setting));
                } catch (ApplicationException) {
                    // it's okay if there is no setting
                }
            }
        }
    }
}

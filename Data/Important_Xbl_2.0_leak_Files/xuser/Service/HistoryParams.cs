using xonline.common.config;
using xonline.common.service;

using xonline.xuser.contract;

namespace xonline.xuser.service
{
    public class HistoryParams
    {
        private string          _storedProc;
        private string          _thresholdSetting;
        private string          _intervalSetting;
        private XEvent.Id       _eventId;
        private string          _message;
        private byte[]          _reasons;
        public bool             _useHash;

        public HistoryParams(string storedProc, string thresholdSetting, string intervalSetting, XEvent.Id eventId, string message, params byte[] reasons)
        {
            _storedProc       = storedProc;
            _thresholdSetting = thresholdSetting;
            _intervalSetting  = intervalSetting;
            _eventId          = eventId;
            _message          = message;
            _reasons          = reasons;
            _useHash          = true;
        }

        public HistoryParams(string storedProc, string thresholdSetting, string intervalSetting, XEvent.Id eventId, string message, bool useHash, params byte[] reasons)
        {
            _storedProc = storedProc;
            _thresholdSetting = thresholdSetting;
            _intervalSetting = intervalSetting;
            _eventId = eventId;
            _message = message;
            _reasons = reasons;
            _useHash = useHash;
        }

        public string StoredProc       { get { return _storedProc; } }
        public int Threshold           { get { return Config.GetIntSetting(_thresholdSetting); } }
        public int Interval            { get { return Config.GetIntSetting(_intervalSetting); } }
        public XEvent.Id EventId       { get { return _eventId; } }
        public string Message          { get { return _message; } }
        public byte[] Reasons          { get { return _reasons; } }
        public bool UseHash            { get { return _useHash; } }
    }
}

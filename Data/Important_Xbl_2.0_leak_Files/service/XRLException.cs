using System;
using System.Runtime.InteropServices;
using System.Text;

namespace xonline.common.service
{
    public interface ExceptionWithHResult {
        HResult HResult { get; set; }
    }

    public interface ExceptionWithoutEvent {
    }

    public interface ExceptionWithEvent {
        XEvent.Id EventId { get; set; }
    }
    
    /// <summary>
    /// This interface identifies retryable errors
    /// </summary>
    public interface IRetryableException
    {
        bool IsRetryable
        {
            get;
        }
    }


    [ComVisible(false)]
    public class XRLExceptionWithoutEvent : Exception, ExceptionWithHResult, ExceptionWithoutEvent,IRetryableException {

       bool _retryable=false;
       
        public XRLExceptionWithoutEvent(HResult hr, Exception innerException, string format, params object[] args)
            : base(String.Format(format, args), innerException)
        {
            HResult = hr;
        }

        public XRLExceptionWithoutEvent(HResult hr, string format, params object[] args)
            : base(String.Format(format, args))
        {
            HResult = hr;
        }
         public XRLExceptionWithoutEvent(HResult hr, Exception innerException, string format, bool isRetryable,params object[] args)
            : base(String.Format(format, args), innerException)
        {
            HResult = hr;
            _retryable=isRetryable;
        }

        public XRLExceptionWithoutEvent(HResult hr, string format, bool isRetryable,params object[] args)
            : base(String.Format(format, args))
        {
            HResult = hr;
            _retryable=isRetryable;
        }

        new public HResult HResult
        {
            get { return (HResult) ((uint) base.HResult); }
            set { base.HResult = (int) ((uint) value); }
        }
        
       public bool IsRetryable
        {
            get {return _retryable;}
            
        }
    }

    [ComVisible(false)]
    public class ExceptionWithEventId : Exception, ExceptionWithEvent,IRetryableException
    {
        XEvent.Id _EventId = XEvent.Id.MC_APPLICATION_ERROR_1;
        
		bool _retryable=false;
        
        public ExceptionWithEventId(XEvent.Id EventId, string message) : base(message)
        {
            _EventId = EventId;
        }


        public ExceptionWithEventId(XEvent.Id EventId, string message, Exception innerException) : base(message, innerException)
        {
            _EventId = EventId;
        }
        
        public ExceptionWithEventId(XEvent.Id EventId, string message, bool isRetryable) : base(message)
        {
            _EventId = EventId;
            _retryable=isRetryable;
        }

        public ExceptionWithEventId(XEvent.Id EventId, string message,bool isRetryable, Exception innerException) : base(message, innerException)
        {
            _EventId = EventId;
            _retryable=isRetryable;
        }

        public XEvent.Id EventId
        {
            get { return _EventId; }
            set { _EventId = value; }
        }

		public bool IsRetryable
        {
            get {return _retryable;}
            
        }
        
        public void AppendInfo(string str)
        {
            _info.Append(str + "\n");
        }

        public override string ToString()
        {
            return base.ToString() + "\nInfo:\n" + _info;
        }

        protected StringBuilder _info = new StringBuilder();
    }

    [ComVisible(false)]
    public class XRLException : ExceptionWithEventId, ExceptionWithHResult,IRetryableException
    {
        
        public XRLException(HResult hr, XEvent.Id EventId, string message) : base(EventId, message)
        {
            HResult = hr;
        }

        public XRLException(HResult hr, XEvent.Id EventId, string message, Exception innerException) : base(EventId, message, innerException)
        {
            HResult = hr;
        }


        public XRLException(HResult hr, XEvent.Id EventId, string format, params object[] args)
            : this(hr, EventId, String.Format(format, args))
        {
        }

        public XRLException(HResult hr, XEvent.Id EventId, Exception innerException, string format, params object[] args)
            : this(hr, EventId, String.Format(format, args), innerException)
        {
        }

		public XRLException(HResult hr, XEvent.Id EventId,bool isRetryable,string message) : base(EventId,message,isRetryable)
        {
            HResult = hr;
        }

        public XRLException(HResult hr, XEvent.Id EventId, string message,bool isRetryable,Exception innerException) : base(EventId, message, isRetryable,innerException)
        {
            HResult = hr;
        }

        public XRLException(HResult hr, XEvent.Id EventId, string format,bool isRetryable, params object[] args)
            : this(hr, EventId, String.Format(format, isRetryable,args))
        {
        }

        public XRLException(HResult hr, XEvent.Id EventId, Exception innerException, string format,bool isRetryable, params object[] args)
            : this(hr, EventId, String.Format(format, args), isRetryable,innerException)
        {

        }

        new public HResult HResult
        {
            get { return (HResult)((uint) base.HResult); }
            set { base.HResult = (int)((uint) value); }
        }

        public static HResult ToHResult(Exception e, HResult hr)
        {
            if (e is ExceptionWithHResult)
            {
                hr = ((ExceptionWithHResult) e).HResult;
            }

            return hr;
        }

        public static HResult DeepToHResult(Exception e, HResult hr)
        {
            if (e is ExceptionWithHResult)
            {
                hr = ((ExceptionWithHResult)e).HResult;
            }
            else
            {
                HResult rawHr = (uint)Marshal.GetHRForException(e);
                if (rawHr.IsFailure())
                {
                    hr = rawHr;
                }
            }

            return hr;
        }

        public static XEvent.Id ToEventId(Exception e, XEvent.Id id)
        {
            if (e is ExceptionWithEventId)
            {
                id = ((ExceptionWithEventId)e).EventId;
            }
            return id;
        }
    }

    //Here is an exception that we would only use to communicate a peek char returning no value
    //This exception ususally would be caught and ignored
    public class PeekCharEndOfStreamException : Exception
    {
        public PeekCharEndOfStreamException() : base()
        {
        }
    }
}

// FseExceptions.cs
// Copyright (c) Microsoft Corporation. All Rights Reserved.

using System;

using STF.common.service;

namespace STF.common.fse
{
    public class FseException : Exception, ExceptionWithHResult {
        protected FseException(HResult hr, string message)
            : base(message)
        {
            HResult = hr;
        }

        protected FseException(HResult hr, string message, Exception innerException)
            : base(message, innerException)
        {
            HResult = hr;
        }

        public new HResult HResult
        {
            get { return (HResult) (uint) base.HResult; }
            set { base.HResult = (int) (uint) value; }
        }
    }

    public class ConfigException : FseException {
        internal ConfigException(HResult hr, string message)
            : base(hr, message)
        {
        }

        internal ConfigException(HResult hr, string message, Exception innerException)
            : base(hr, message, innerException)
        {
        }
    }

    public class InternalException : FseException {
        internal InternalException(HResult hr, string message)
            : base(hr, message)
        {
        }

        internal InternalException(HResult hr, string message, Exception innerException)
            : base(hr, message, innerException)
        {
        }
    }

    public class MethodException : FseException, ExceptionWithoutEvent {
        internal MethodException(HResult hr, string message)
            : base(hr, message)
        {
        }

        internal MethodException(HResult hr, string message, Exception innerException)
            : base(hr, message, innerException)
        {
        }
    }

    public class ParameterException : FseException, ExceptionWithoutEvent {
        internal ParameterException(HResult hr, string message)
            : base(hr, message)
        {
        }

        internal ParameterException(HResult hr, string message, Exception innerException)
            : base(hr, message, innerException)
        {
        }
    }

    public class CacheException : FseException {
        internal CacheException(HResult hr, string message)
            : base(hr, message)
        {
        }

        internal CacheException(HResult hr, string message, Exception innerException)
            : base(hr, message, innerException)
        {
        }
    }

    public class ApplicationException : FseException
    {
        public ApplicationException(HResult hr, string message)
            : base(hr, message)
        {
        }

        public ApplicationException(HResult hr, string message, Exception innerException)
            : base(hr, message, innerException)
        {
        }
    }

    public class DatabaseException : FseException
    {
        public DatabaseException(HResult hr, string message)
            : base(hr, message)
        {
        }

        public DatabaseException(HResult hr, string message, Exception innerException)
            : base(hr, message, ((innerException is XRLException) && (innerException.InnerException != null)) ? innerException.InnerException : innerException)
        {
        }
    }

    public class UnhandledException : ExceptionWithEventId, ExceptionWithHResult
    {
        public UnhandledException(HResult hr, XEvent.Id eventId, string message) : base(eventId, message)
        {
            HResult = hr;
        }

        public UnhandledException(HResult hr, XEvent.Id eventId, string message, Exception innerException) : base(eventId, message, innerException)
        {
            HResult = hr;
        }

        public new HResult HResult
        {
            get { return (HResult) (uint) base.HResult; }
            set { base.HResult = (int) (uint) value; }
        }
    }
}

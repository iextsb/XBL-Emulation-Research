//live-specific attributes and exceptions

using System;
using ServerTestFramework.LiveService;

namespace ServerTestFramework
{
    /// <summary>
    /// Custom Exception class to carry and identify failures with an HResult
    /// </summary>
    public class HResultException : Exception
    {
        public override string Message
        {
            get {
                return base.Message + ": " + Global.XErrToString(HR);
            }
        }
        public uint HR; 
        public HResultException( uint hr ) : base() { HR = hr; }
        public HResultException( uint hr, string message) : base(message) { HR = hr; }
        public HResultException( uint hr, string message, Exception inner) : base(message, inner) { HR = hr; }
    }

    /// <summary>
    /// Custom Exception class to carry and identify failures with an X-Err
    /// </summary>
    public class XErrException : Exception
    {
        public uint XErr; 
        public XErrException( uint xErr ) : base() { XErr = xErr; }
        public XErrException( uint xErr, string message) : base(message) { XErr = xErr; }
        public XErrException( uint xErr, string message, Exception inner) : base(message, inner) { XErr = xErr; }
    }

    /// <summary> Indicates that the test tree should be regenerated if the current environment changes.  Only applicable to the top-level node of a tree. </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited=true, AllowMultiple=false)]
    public class ReloadOnEnvironmentChangeAttribute: Attribute
    {
    };
}

//live-specific attributes and exceptions

using System;
using ServerTestFramework.LiveService;

namespace ServerTestFramework
{
    /// <summary>
    /// Same as UnexpectedTestResult from the core, only with an xrl.
    /// </summary>
    public class UnexpectedXRLTestResultException : UnexpectedTestResultException
    {
        public XRLPayload xrl=null;
        public UnexpectedXRLTestResultException() : base() {}
        public UnexpectedXRLTestResultException(string message) : base(message) {}
        public UnexpectedXRLTestResultException(string message, Exception inner) : base(message, inner) {}
    }
}

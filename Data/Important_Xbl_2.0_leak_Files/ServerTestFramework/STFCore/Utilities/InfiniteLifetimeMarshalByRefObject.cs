using System;
using System.Security.Permissions;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// This overrides the lease provided on a MarshalByRef object so that it doesn't
    /// timeout during debugging or otherwise.
    /// </summary>
    public class InfiniteLifetimeMarshalByRefObject : MarshalByRefObject
    {
        [SecurityPermission(SecurityAction.LinkDemand, Flags = SecurityPermissionFlag.Infrastructure)]
        public override Object InitializeLifetimeService()
        {
            return null;
        }
    }
}

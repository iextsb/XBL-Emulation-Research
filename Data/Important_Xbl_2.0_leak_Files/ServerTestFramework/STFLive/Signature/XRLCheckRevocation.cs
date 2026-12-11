using System;
using System.IO;
using System.Net;
using System.Text;
using System.Security.Cryptography;
using xonline.common.config;
using ServerTestFramework.LiveService;
using xonline.common.service;
using xonline.common.protocol;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.Signature
{
    public class XRLCheckRevocation : XRLPayload<CheckRevocationRequest, CheckRevocationResponse>
    {
        public static RandomEx RandGen = new RandomEx();
        public static SHA1Managed SHA1 = new SHA1Managed();

        public static ContentTuple GetRandomContentTuple()
        {
            ContentTuple tuple = new ContentTuple();
            tuple.TitleId = (uint)RandGen.Next();
            tuple.TitleVersion = (uint)RandGen.Next();
            tuple.ConsolePuid = RandGen.NextPuid();
            RandGen.NextBytes(tuple.ConsoleId);
            tuple.UserPuid[0] = RandGen.NextPuid();
            tuple.Digest = RandGen.GenerateRandomBlob(20);

            return tuple;
        }

        public XRLCheckRevocation(uint numTuples)
        {
            this.Request.NumContentTuples = numTuples;
            this.Request.Tuples = new xonline.common.protocol.ContentTuple[numTuples];
            for (uint i = 0; i < numTuples; i++)
            {
                this.Request.Tuples[i] = GetRandomContentTuple();
            }
        }

        /// <summary>
        /// Overrides the XRLPayload base write stream function which uses 
        /// reflection to determine what to write to the stream. CheckRevocation
        /// is a high TPS api, so this makes the request a bit quicker.
        /// </summary>
        /// <param name="binaryWriter">The stream to write this object to</param>
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(this.Request.NumContentTuples);
            for (int i = 0; i < this.Request.NumContentTuples; i++)
            {
                this.Request.Tuples[i].WriteStream(binaryWriter);
            }
        }

        protected override void SetServices()
        {
            Slot.ClearServices();
            Slot.AddService(XOService.Signature_Server);
        }

        public override bool Execute()
        {
            return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xsig));
        }
    }

    /// <summary>
    /// Provides a few extensions methods to the service classes to allow for a
    /// bit more testability.
    /// </summary>
    public static class ContentTupleExtensions
    {
        private static Type ContentTupleType;
        private static System.Reflection.FieldInfo manualArraySizeInfo;

        static ContentTupleExtensions()
        {
            ContentTupleType = typeof(ContentTuple);
            manualArraySizeInfo = ContentTupleType.GetField("manualArraySize", 
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        }

        public static void SetManualArraySize(this ContentTuple tuple, Boolean manualArraySize)
        {
            manualArraySizeInfo.SetValue(tuple, manualArraySize);
        }
    }
}

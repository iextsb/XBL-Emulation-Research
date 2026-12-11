using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using System.Net;
using xonline.common.config;
using xonline.common.service;

using ServerTestFramework.LiveService.Vortex;

namespace ServerTestFramework.LiveService.StringServer
{    
    /// <summary>
    /// Summary description for XRLLogString.
    /// </summary>
    public class XRLLogString : XRLPayload
    {        
        public ushort logLinesLength;
        
        [XRLPayloadFld(SizeParam="logLinesLength")]
        public string ll;

        public virtual string logLine
        {
            get
            {
                return ll;
            }
            set
            {
                ll = value;                
            }
        }

        public XRLLogString()
        {
            ServiceId = XOService.StringService;
            this.Slot.AddService(XOService.StringService);
        }

        protected override string GetServiceName()
        {
            return @"/msgserver/logstring.ashx";
        }


        override public bool Execute()
        {                         
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
        }

        protected override void ReadResponse(MemoryStream responseStream)
        {
            // override this so base class doesn't throw exception
            // this is really handled by Execute
        }
    }

    /// <summary>
    /// Summary description for XRLLogString.
    /// </summary>
    public class XRLLogBinary : XRLLogString
    {
        [WireInfo(Serialize = false)] //Hide me!
        public int logBytesLength;

        [XRLPayloadFld(SizeParam = "logBytesLength")]
        public byte[] logBytes;

        public override string logLine
        {
            get
            {
                return ll;
            }
            set
            {
                ll = value;
                string[] strings = logLine.Split('|');
                List<VortexEtxField> fields = new List<VortexEtxField>();
                if (strings.Length >= 1)
                    fields.Add(new VortexEtxField(EtxFieldType.Special, 1, new VortexEtxField(EtxFieldType.String, 1, strings[0])));

                for (int k = 1; k < strings.Length; k++)
                    fields.Add(new VortexEtxField(EtxFieldType.String, (uint)k + 1, strings[k]));

                VortexEtxEvent evt = new VortexEtxEvent(fields, 1);
                VortexEtxMessage msg = new VortexEtxMessage(new VortexEtxEventBatch(evt), VortexProtocolType.DistMon);
                logBytes = msg.ToArray();
                logBytesLength = logBytes.Length;
            }
        }

        protected override string GetServiceName()
        {
            return @"/msgserver/logbinary.ashx";
        }        
    }
}


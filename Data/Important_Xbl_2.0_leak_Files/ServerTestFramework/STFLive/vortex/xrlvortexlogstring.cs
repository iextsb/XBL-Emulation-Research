using System;
using System.IO;
using System.Runtime.InteropServices;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using System.Net.Sockets;
using System.Net;
using System.Collections.Generic;
using xonline.common.service;
using xonline.common.config;
using xonline.common.utilities;
using xonline.common.core.etx;


namespace ServerTestFramework.LiveService.Vortex
{
    /// <summary>
    /// Summary description for XRLLogString.
    /// </summary>
    public class XRLLogStringVortex : XRLPayload
    {
        public ushort logLinesLength;

        [XRLPayloadFld(SizeParam = "logLinesLength")]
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

        public XRLLogStringVortex()
        {
            ServiceId = XOService.Vortex;
            this.Slot.AddService(XOService.Vortex);            
        }

        protected override string GetServiceName()
        {
            return @"/vortex/logstring.ashx";
        }


        override public bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VortexUtil.vortex_VirtualInterface));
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
    public class XRLLogBinaryVortex : XRLLogStringVortex
    {
        [WireInfo(Serialize = false)] //Hide me!
        public int logBytesLength;

        [XRLPayloadFld(SizeParam = "logBytesLength")]
        public byte[] logBytes;

        [WireInfo(Serialize = false)] //Hide me!
        public VortexEtxMessage message;        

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
            return @"/vortex/logbinary.ashx";
        }

        public override void ManualPopulateSlot()
        {
            PopulateSlot(ref Slot);
            
            //Uhh anything better than this?
            Slot.userPuid0 = 1;
            Slot.userPuid1 = 2;
            Slot.userPuid2 = 3;
            Slot.userPuid3 = 4;
            Slot.liNonce = (long)VortexUtil.nonceMagicNumber;
            
            AutoValueTestHelper culture = null;
            byte languageId = 0;
            byte countryId = 0;

            if (message != null)
            {
                foreach (VortexEtxEvent evt in message.Batch.Events)
                {
                    foreach (VortexEtxField f in evt.Fields)
                    {
                        FillInData(evt, f, ref languageId, ref countryId, ref culture, false);
                    }
                    
                    foreach (VortexEtxField f in evt.HeaderFields)
                    {
                        FillInData(evt, f, ref languageId, ref countryId, ref culture, true);
                    }
                    
                    //After we're done with the event clean up on the culture - it needs both language and country to be present
                    if (culture != null)
                    {
                        string[] arr = Locale.BuildValidLocaleList((uint)languageId, (uint)languageId, CountryDictionary.CountryCode(countryId));
                        if (arr.Length > 0)
                            culture.ExpectedValue = arr[0];
                    }
                }
            }
            ManualSlotSetup =true;
        }

        public void FillInData(VortexEtxEvent evt, VortexEtxField f, ref byte languageId, ref byte countryId, ref AutoValueTestHelper culture, bool fromHeader)
        {
            if (f.FieldValue is AutoValueTestHelper)
            {
                ManualSlotSetup = true;

                AutoValueTestHelper avh = (AutoValueTestHelper)f.FieldValue;
                
                DataField fDef;
                if (fromHeader)
                    fDef = evt.GetHeaderDefinition(f.FieldId);
                else
                    fDef = evt.GetFieldDefinition(f.FieldId);

                if (fDef == null)
                    return;
                switch (avh.AvType)
                {
                    case AutoValues.CountryId:
                        {
                            if (avh.PushValue != null)
                            {
                                byte value = Convert.ToByte(avh.PushValue);

                                if (value == Byte.MaxValue)
                                {
                                    value = (byte)103;
                                    avh.PushValue = value;
                                }

                                Slot.SetRegionInfo(value, 0);

                                try
                                {
                                    if (fDef.InType == DataFieldType.AnsiString) //Convert it, otherwise keep the value
                                        avh.ExpectedValue = CountryDictionary.CountryCode(value);
                                }
                                catch (Exception)
                                {
                                    avh.ExpectedValue = String.Empty;
                                }
                                countryId = value;
                            }
                        }
                        break;
                    case AutoValues.FlowToken:
                        {
                            if (avh.ExpectedValue == null)
                            {
                                if (fDef.InType == DataFieldType.UInt64)
                                    avh.ExpectedValue = Slot.flowToken;
				else
                                    avh.ExpectedValue = new Floken(Slot.flowToken).ToString();
                            }

                        }
                        break;
                    case AutoValues.CultureId:
                        {
                            culture = avh;
                        }
                        break;
                    case AutoValues.Ipv4Address:
                        {
                            if (avh.ExpectedValue == null)
                            {
                                if (fDef.InType == DataFieldType.UInt32)
                                {
                                    avh.ExpectedValue = VortexUtil.ConvertIPToNetwork(VortexUtil.LocalIPAddress());
                                }
                                else
                                    avh.ExpectedValue = VortexUtil.LocalIPAddress().ToString();
                            }
                        }
                        break;
                    case AutoValues.LanguageId:
                        {
                            if (avh.PushValue != null)
                            {
                                UInt32 maxVal = UserFlagsUtil.XONLINE_USER_LANGUAGE_MASK >> UserFlagsUtil.XONLINE_USER_LANGUAGE_SHIFT;
                                byte value = Convert.ToByte(avh.PushValue);

                                if (value > maxVal)
                                {
                                    value = (byte)10;
                                    avh.PushValue = value;
                                }

                                Slot.SetRegionInfo(0, value);

                                try
                                {
                                    if (fDef.InType == DataFieldType.AnsiString)
                                        avh.ExpectedValue = Locale.NeutralCultureFromLanguage(value);
                                }
                                catch (Exception)
                                {
                                    avh.ExpectedValue = String.Empty;
                                }
                                languageId = (byte)value;
                            }
                        }
                        break;
                    case AutoValues.MachineId:
                        {
                            if (avh.PushValue != null)
                                Slot.machinePuid = Convert.ToUInt64(avh.PushValue);
                        }
                        break;
                    case AutoValues.Timestamp:
                        {
                            if (avh.ExpectedValue == null)
                            {
                                if (fDef.InType == DataFieldType.UInt64)
                                    avh.ExpectedValue = (ulong)message.Batch.BaseTimestamp;
                                else if (fDef.InType == DataFieldType.Int64)
                                    avh.ExpectedValue = (long)message.Batch.BaseTimestamp;
                                else
                                    avh.ExpectedValue = DateTime.FromFileTimeUtc(message.Batch.BaseTimestamp).ToString("yyyy/MM/dd HH:mm:ss.fff");
                            }
                        }
                        break;
                    case AutoValues.TitleId:
                        {
                            if (avh.PushValue != null)
                                Slot.titleId = Convert.ToUInt32(avh.PushValue);
                        }
                        break;
                    case AutoValues.LogStringId:
                        break;
                    case AutoValues.MembershipType:
                        {
                            if (avh.PushValue != null)
                            {
                                byte value = Convert.ToByte(avh.PushValue);

                                if (value == Byte.MaxValue)
                                {
                                    value = (byte)3;
                                    avh.PushValue = value;
                                }

                                Slot.userFlag0 = UserFlagsUtil.SetUserTierId(Slot.userFlag0, value);
                                Slot.userFlag1 = UserFlagsUtil.SetUserTierId(Slot.userFlag1, (byte)0);
                                Slot.userFlag2 = UserFlagsUtil.SetUserTierId(Slot.userFlag2, (byte)0);
                                Slot.userFlag3 = UserFlagsUtil.SetUserTierId(Slot.userFlag3, (byte)0);

                                try
                                {
                                    if (fDef.InType == DataFieldType.AnsiString)
                                        avh.ExpectedValue = xonline.common.service.XOn.UserTierToString(value);
                                }
                                catch (Exception)
                                {
                                    avh.ExpectedValue = String.Empty;
                                }
                            }
                        }
                        break;
                    case AutoValues.PrimarySgNonce:
                        {
                            avh.ExpectedValue = VortexUtil.nonceMagicNumber;
                        }
                        break;
                    default:
                        avh.ExpectedValue = ""; //Empty string if unsupported.
                        break;
                }
                if (avh.ExpectedValue == null) //If purposefully left null it means it will get filled in with the push value.
                    avh.ExpectedValue = avh.PushValue;
            }
        }
    }
}



// Author: mayankd
//
using System;
using System.IO;
using System.Web;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Data.SqlClient;

using xonline.common.config;
using xonline.common.community;
using xonline.common.mgmt;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.sql.webstore;

namespace xonline.server.messaging.fd
{
    internal class SendSystemMessageHandler : MessagingHandlerBase
    {
        private readonly SendSystemMessageMsg _request;
        private readonly SendSystemMessageReply _response;
        private static uint _nextid = 0;
        private static uint _endid = 0;
        private static object _glob = new object();

        public SendSystemMessageHandler(BaseHeader header)
            : base(header)
        {
            _request = new SendSystemMessageMsg();
            _response = new SendSystemMessageReply();

            //Set the default to success...
            _response.hr = HResult.E_FAIL;
        }

        //-----------------------------------------------------------------------------------
        // Handle errors during processing
        //-----------------------------------------------------------------------------------
        public override HResult ProcessError(HResult hr)
        {
            // Put the hresult in the response
            _response.hr = hr;
            return HResult.S_OK;
        }

        //-----------------------------------------------------------------------------------
        // Log the activity
        //-----------------------------------------------------------------------------------
        public override void LogResults()
        {
            Xom.Log(XomAreaName.messagingfdLog, "SNS|{0:X}:{1:X}|{2}|{3}|{4:X}|{5:X16}|{6:X}|{7:X}|{8:X}|{9:X}|{10:X}|{11}",
                    SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, (Puid)_request.qwSenderContext,
                    (TitleId)_request.dwTitleID, _request.dwRegion, _request.dtSentTime, _request.dwMessageFlags,
                    _request.wExpireMinutes, _request.cbDetails, _request.bMessageType, _response.dwMessageID, _response.hr);
        }

        //-----------------------------------------------------------------------------------
        // Give the superclass access to the response
        //-----------------------------------------------------------------------------------
        protected override XRLObject2 GetResponse()
        {
            _response.header.dwSeqNum = m_header.dwSeqNum;
            _response.header.sgaddr = m_header.sgaddr;

            return (_response);
        }

        //-----------------------------------------------------------------------------------
        // Process the incoming request and generate the response
        //-----------------------------------------------------------------------------------
        public override void ProcessRequest()
        {
            //Check the extended size of the message, we need to make sure
            //that the message is deserialized properly. This is taken care of by the
            //protocol deserialization in ...
            _request.ReadFromRequest(HttpContext.Current.Request);

            //Run through the validation grid
            SendSystemMessageValidation.ValidateWithException(_request);

            //Actually send the message
            try
            {
                _response.dwMessageID = SProcSystemMessageSend();
            }
            catch (Exception e)
            {
                throw new XRLException(HResult.E_FAIL, XEvent.Id.MESSAGING_SENDSYSTEMMESSAGE_DATABASE_FAILURE, "Database exception occurred", e);
            }
            _response.hr = HResult.S_OK;
        }

        private uint SProcSystemMessageSend()
        {
            uint nextid = GetNextSystemMessageId();
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                // Call the sproc
                ws.StoredProc = "dbo.p_xmsg_system_message_send";
                ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                ws.AddParameter("@i_title_id_from", _request.dwTitleID);
                ws.AddParameter("@i_region", _request.dwRegion);
                ws.AddParameter("@bi_sender_context", _request.qwSenderContext);
                ws.AddParameter("@si_message_type", _request.bMessageType);
                ws.AddParameter("@i_message_flags", _request.dwMessageFlags);
                ws.AddParameter("@vc_sender_name", _request.szSenderName);
                ws.AddParameter("@dt_sent_time", _request.dtSentTime);
                ws.AddParameter("@si_expire_minutes", _request.wExpireMinutes);
                ws.AddParameter("@si_properties_size", _request.cbDetails);
                ws.AddParameter("@vb_properties", _request.details.ToArray());
                ws.AddParameter("@vc_description", _request.szDescription);
                ws.AddParameter("@i_message_id", nextid);

                foreach (int physicalParititon in WSClient.GetPhysicalPartitions(ConfigUtil.UodbWebstoreApp))
                {
                    ws.PhysicalPartition = physicalParititon;

                    //This method will retrieve the list of physical database connections available for the above physical partition
                    //and fire it on them, using cached connections if available.
                    ws.ExecuteNonQuery();

                    HResult hr = (uint)ws.GetIntParameter("@RETVAL");
                    if (hr.IsFailure())
                    {
                        throw new XRLException(HResult.E_FAIL, XEvent.Id.MESSAGING_SENDSYSTEMMESSAGE_SPROC_ERROR,
                            "p_xmsg_system_message_send returned failure hr={0}", hr);
                    }
                }
            }
            return nextid;
        }

        //TODO: This uses the same methodology as the INH and we should possibly think of a better way to do this for the FDs, they will recycle more often
        //than the INH.
        private uint GetNextSystemMessageId()
        {
            uint nextid = 0;
            lock (_glob)
            {
                if (_nextid == _endid)
                {
                    using(SqlConnection cxn = new SqlConnection(ConfigUtil.NpdbConnectionString))
                    {
                        cxn.Open();
                        using (SqlCommand cmd = new SqlCommand("p_xmsg_system_messages_get_ids", cxn))
                        {
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.HasRows && reader.Read())
                                {
                                    _nextid = (uint)reader.GetInt32(0);
                                    _endid = (uint)reader.GetInt32(1);
                                }
                                else
                                {
                                    throw new XRLException(HResult.E_FAIL, XEvent.Id.MESSAGING_SENDSYSTEMMESSAGE_SYSID_ERROR, "p_xmsg_system_messages_get_ids returned no rows");
                                }
                            }
                        }
                    }
                }
                nextid = _nextid | MsgDefs.XONLINE_MSG_ID_SYSTEM_MESSAGE;
                _nextid = (_nextid + 1) & MsgDefs.XONLINE_MSG_ID_BASE_MASK;
            }
            return nextid;
        }
    }
}

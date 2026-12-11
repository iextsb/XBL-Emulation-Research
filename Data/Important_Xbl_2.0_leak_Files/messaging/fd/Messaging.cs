//
// Forwarder.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// Author: dberke
//
using System;
using System.Text;
using System.IO;
using System.Web;
using System.Diagnostics;
using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.protocol;
using xonline.common.service;

namespace xonline.server.messaging.fd
{
    //-----------------------------------------------------------------------------------
    // Forward messages to messaging
    //-----------------------------------------------------------------------------------
    public class Messaging : IHttpHandler
    {
        public void ProcessRequest(HttpContext httpCtx)
        {
            // just for kicks, make sure this is cached.
            HttpContext ctx = HttpContext.Current;
            MemoryStream response = new MemoryStream();
            HResult hr = HResult.S_OK;
            
            // This is the first step, so log the request to the debug stream
            LogFDRequest();

            MessagingHandlerBase handler = null;
            XomRequestTimeElapsed elapsed = new XomRequestTimeElapsed();

            try 
            {
                // Get the handler 
                MessagingHandlerBase.GetHandler(out handler);
                handler.ProcessRequest();

                MessagingPerAPICounters.Total.SuccessRate.Increment();
                MessagingPerAPICounters.Total[MessagingHandlerBase.GetRequestTypeName(handler.m_header.dwMsgType)].SuccessRate.Increment();
            }
            catch(Exception e)
            {
                XEvent.Id eventId = XEvent.Id.MC_APPLICATION_ERROR;
                hr = HResult.XONLINE_E_SERVER_ERROR;
                XRLException xrle = e as XRLException;
                if (xrle != null)
                {
                    hr = xrle.HResult;
                    eventId = xrle.EventId;
                }

                if (eventId != XEvent.Id.MESSAGING_DO_NOT_LOG_EVENT)
                {
                    Xom.NtEvent(eventId, "Error processing request.\r\nException: {0}\r\nMessage type: {1}: {2}\r\nUser ID: {3}",
                        e.ToString(),
                        (handler == null) ? 0 : handler.m_header.dwMsgType,
                        (handler == null) ? "unknown" : MessagingHandlerBase.GetRequestTypeName(handler.m_header.dwMsgType),
                        (Puid)((handler == null) ? 0 : handler.m_qwUserID));
                }
                
                if (handler != null)
                {
                    hr = handler.ProcessError(hr);
                    MessagingPerAPICounters.Total[MessagingHandlerBase.GetRequestTypeName(handler.m_header.dwMsgType)].FailureRate.Increment();
                }

                MessagingPerAPICounters.Total.FailureRate.Increment();
            }
            finally
            {
                if (handler != null)
                {
                    handler.WriteResponse(response);
                    handler.LogResults();
                    MessagingPerAPICounters.Total[MessagingHandlerBase.GetRequestTypeName(handler.m_header.dwMsgType)].RequestsPerSecond.Increment();
                    MessagingPerAPICounters.Total[MessagingHandlerBase.GetRequestTypeName(handler.m_header.dwMsgType)].ResponseTimeAvg.IncrementBy(elapsed.MillisecondsElapsed);
                    MessagingPerAPICounters.Total[MessagingHandlerBase.GetRequestTypeName(handler.m_header.dwMsgType)].ResponseTimeAvgBase.Increment();
                }

                MessagingPerAPICounters.Total.RequestsPerSecond.Increment();
                MessagingPerAPICounters.Total.ResponseTimeAvg.IncrementBy(elapsed.MillisecondsElapsed);
                MessagingPerAPICounters.Total.ResponseTimeAvgBase.Increment();
            }

            byte[] rgbResponse = response.ToArray();
            XRLUtil.SetXRLResponse(HttpContext.Current.Response, XOService.MessagingService, 0, hr, (rgbResponse.Length > 0) ? rgbResponse : null);
        }


        public bool IsReusable {
            get { return(true); }
        }

        //-------------------------------------------------------------------------------
        // LogFDRequest - Log the incoming request
        //-------------------------------------------------------------------------------
        public static void LogFDRequest()
        {
            Xom.Trace(XomAreaName.messagingfd, LogLevel.L_NORMAL, "Request: Url={0} User-Agent={1}\r\n{2}",
                      HttpContext.Current.Request.RawUrl, HttpContext.Current.Request.UserAgent,
                      StreamToString(HttpContext.Current.Request.InputStream, true));
        }

        //-------------------------------------------------------------------------------
        // StreamToString - returns a string representation of a stream
        //-------------------------------------------------------------------------------
        private static string StreamToString(Stream stream, bool fShowOffset)
        {
            if(stream == null) {
                return("");
            }

            // Store the original position of the stream
            long lOriginalPos = stream.Position;

            // Seek to the beginning of the stream
            stream.Seek(0, SeekOrigin.Begin);

            StringBuilder sb = new StringBuilder();

            // We will build lines of the format:
            // "00000000 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00    ................"
            uint dwOffset = 0;
            while(dwOffset < stream.Length) {
                // Add the offset if requested
                if(fShowOffset) {
                    sb.Append(dwOffset.ToString("X8"));
                    sb.Append(" ");
                }

                long lLineStartPos = stream.Position;

                // Display the raw bytes
                for(uint iByte = 0; iByte < 16; iByte++) {
                    if(dwOffset + iByte < stream.Length) {
                        byte b = (byte)stream.ReadByte();
                        sb.Append(b.ToString("X2"));
                        sb.Append(" ");
                    } else {
                        sb.Append("   ");
                    }
                }

                // We want 4 spaces between the byte and character display (one space already follows the last byte)
                sb.Append("   ");

                // Go back to the start of the line
                stream.Seek(lLineStartPos, SeekOrigin.Begin);

                // Display the bytes as characters
                for(uint iByte = 0; iByte < 16; iByte++) {
                    if(dwOffset + iByte < stream.Length) {
                        byte b = (byte)stream.ReadByte();

                        if(0x20 <= b && 0x7E >= b) {// C's isprint function
                            sb.Append((char)b);
                        } else {
                            sb.Append(".");
                        }
                    } else {
                        sb.Append(" ");
                    }
                }

                // End the line
                sb.Append("\r\n");

                dwOffset += 16;
            }

            // Put the stream back where we found it
            stream.Seek(lOriginalPos, SeekOrigin.Begin);

            return(sb.ToString());
        } 
    }


    [XomPerformanceCounterCategoryAttr( "Messaging FD - API", "XBox Live Messaging Service Frontdoor: Per API Info" )]
    public class MessagingPerAPICounters : XomPerformanceCounterCategory
    {
        public MessagingPerAPICounters() : base(true)
        {
        }
        
        public virtual MessagingPerAPICounters this[string APIName]
        {
            get
            {
                return (MessagingPerAPICounters) GetInstance(APIName);
            }
        }

        static public MessagingPerAPICounters Total = new MessagingPerAPICounters();

        [XomPerformanceCounterAttr(
            "Requests per Second", 
            "Number of requests per second", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter RequestsPerSecond;

        [XomPerformanceCounterAttr(
            "Average Response Time", 
            "Average time a request takes to be processed.", 
             PerformanceCounterType.AverageTimer32)]
        public PerformanceCounter ResponseTimeAvg;
        
        [XomPerformanceCounterAttr(
            "Average Respone Time Base", 
            "Base for Average time a request takes to be processed.",
             PerformanceCounterType.AverageBase)]
        public PerformanceCounter ResponseTimeAvgBase;

        [XomPerformanceCounterAttr(
            "Success Rate", 
            "Number of requests succeeded per second.", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter SuccessRate;

        [XomPerformanceCounterAttr(
            "Failure Rate", 
            "Number of requests failed per second.",
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter FailureRate;

    }


}

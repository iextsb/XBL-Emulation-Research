using System;
using System.Collections.Generic;
using System.Net;
using System.Web;

using xonline.common.service;

namespace xonline.server.activeauth.gateway
{
    public class RequestHeaderHandler
    {
        public static void Copy(string name, HttpRequest src, HttpWebRequest dest)
        {
            switch (name = name.ToLowerInvariant())
            {
                case "accept"            : dest.Accept = src.Headers["accept"];    break;
                case "connection"        : throw new NotImplementedException();
                case "content-length"    : dest.ContentLength = src.ContentLength; break;
                case "content-type"      : dest.ContentType = src.ContentType;     break;
                case "date"              :                                         break;
                case "expect"            : dest.Expect = src.Headers["expect"];    break;
                case "host"              :                                         break;

                case "if-modified-since" :
                    DateTime dateTime;

                    if (DateTime.TryParse(src.Headers["if-modified-since"], out dateTime))
                    {
                        dest.IfModifiedSince = dateTime;
                    }

                    break;

                case "referer"           : dest.Referer = src.Headers["referer"];  break;
                case "range"             : RangeHandler(src, dest);                break;
                case "transfer-encoding" : TransferEncodingHandler(src, dest);     break;
                case "user-agent"        : dest.UserAgent = src.UserAgent;         break;



                default:
                    dest.Headers.Add(name, src.Headers[name]);
                    break;
            }
        }

        
        // -------------------------------------------------------------------------
        // http://www.w3.org/Protocols/rfc2616/rfc2616-sec14.html
        // A byte range operation MAY specify a single range of bytes, or a set of ranges within a single entity.
        //   ranges-specifier = byte-ranges-specifier
        //   byte-ranges-specifier = bytes-unit "=" byte-range-set
        //   byte-range-set  = 1#( byte-range-spec | suffix-byte-range-spec )
        //   byte-range-spec = first-byte-pos "-" [last-byte-pos]
        //   first-byte-pos  = 1*DIGIT
        //   last-byte-pos   = 1*DIGIT
        // -------------------------------------------------------------------------
        private static void RangeHandler(HttpRequest src, HttpWebRequest dest)
        {
            try
            {
                string[] byteRangesSpecifiers = src.Headers["range"].Split('=');
                string bytesUnit = null;
                string[] rangeSets = null;

                if (2 == byteRangesSpecifiers.Length)
                {
                    bytesUnit = byteRangesSpecifiers[0];
                    rangeSets = byteRangesSpecifiers[1].Split(',');
                }

                if (!string.IsNullOrEmpty(bytesUnit))
                {
                    foreach (string rangeSet in rangeSets)
                    {
                        string[] bytePos = rangeSet.Split('-');
                        int firstBytePos;
                        int lastBytePos;

                        if (2 == bytePos.Length)
                        {
                            if (0 == bytePos[1].Length)
                            {
                                firstBytePos = int.Parse(bytePos[0]);
                                dest.AddRange(bytesUnit, firstBytePos);
                            }
                            else if (0 == bytePos[0].Length)
                            {
                                lastBytePos = int.Parse(bytePos[1]) * -1;
                                dest.AddRange(bytesUnit, lastBytePos);
                            }
                            else
                            {
                                firstBytePos = int.Parse(bytePos[0]);
                                lastBytePos = int.Parse(bytePos[1]);
                                dest.AddRange(bytesUnit, firstBytePos, lastBytePos);
                            }
                        }
                    }
                }
            }
            catch
            {
                // http://www.w3.org/Protocols/rfc2616/rfc2616-sec14.html
                // The recipient of a byte-range-set that includes one or more syntactically invalid byte-range-spec
                // values MUST ignore the header field that includes that byte-range-set.
                // AKA The entire range set should be ignored if there are any errors in it.
            }
        }


        // -------------------------------------------------------------------------
        // The .Net implementation doesn't seem to agree exactly with the rfc as "chunked" 
        // doesn't seem to be a required value, just one possible value.
        // However the below implementation should at least work given a valid value is 
        // copied from the src header and the SendChunked property does the right thing.
        //
        // http://www.w3.org/Protocols/rfc2616/rfc2616-sec14.html#sec14.41
        // The Transfer-Encoding general-header field indicates what (if any) type of transformation
        // has been applied to the message body in order to safely transfer it between the sender
        // and the recipient. This differs from the content-coding in that the transfer-coding
        // is a property of the message, not of the entity.
        //      Transfer-Encoding       = "Transfer-Encoding" ":" 1#transfer-coding
        // Transfer-codings are defined in section 3.6. An example is: 
        //      Transfer-Encoding: chunked
        // If multiple encodings have been applied to an entity, the transfer- codings MUST be
        // listed in the order in which they were applied. Additional information about the 
        // encoding parameters MAY be provided by other entity-header fields not defined by this specification.
        //
        // http://www.w3.org/Protocols/rfc2616/rfc2616-sec3.html#sec3.6
        // Transfer-coding values are used to indicate an encoding transformation that has been,
        // can be, or may need to be applied to an entity-body in order to ensure "safe transport"
        // through the network. This differs from a content coding in that the transfer-coding
        // is a property of the message, not of the original entity.
        //        transfer-coding         = "chunked" | transfer-extension
        //        transfer-extension      = token *( ";" parameter )
        // Parameters are in the form of attribute/value pairs. 
        //        parameter               = attribute "=" value
        //        attribute               = token
        //        value                   = token | quoted-string
        //
        // http://www.w3.org/Protocols/rfc2616/rfc2616-sec3.html#sec3.6
        // Whenever a transfer-coding is applied to a message-body, the set of transfer-codings MUST 
        // include "chunked", unless the message is terminated by closing the connection. 
        // When the "chunked" transfer- coding is used, it MUST be the last transfer-coding 
        // applied to the message-body. The "chunked" transfer-coding 
        // MUST NOT be applied more than once to a message-body. 
        // -------------------------------------------------------------------------
        public static void TransferEncodingHandler(HttpRequest src, HttpWebRequest dest)
        {
            string header = src.Headers["Transfer-Encoding"].Trim();

            int idx = header.LastIndexOf(",", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                if (string.Equals(header.Substring(idx + 1).Trim(), "chunked", StringComparison.OrdinalIgnoreCase))
                {
                    dest.SendChunked = true;
                    dest.TransferEncoding = header.Substring(0, idx).Trim();
                }
                else
                {
                    throw new XRLExceptionWithoutEvent(HResult.XONLINE_E_AUTHSG_TRANSFERENCODING_HEADER_NOTVALID,
                        "When the chunked transfer- coding is used, it MUST be the last transfer-coding applied to the message-body.");
                }
            }
            else if (string.Equals(src.Headers["Transfer-Encoding"], "chunked", StringComparison.OrdinalIgnoreCase))
            {
                dest.SendChunked = true;
            }
            else
            {
                throw new XRLExceptionWithoutEvent(HResult.XONLINE_E_AUTHSG_TRANSFERENCODING_HEADER_NOTVALID, "Transfer-Encoding header MUST include chunked.");
            }
        }
    }
}

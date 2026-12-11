// Author: mayankd
//
using System;
using System.IO;
using System.Collections.Generic;
using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.mgmt;
using xonline.common.config;
using xonline.common.community;

namespace xonline.server.messaging.fd
{
    /// <summary>
    /// IMPORTANT!: When adding values here, remember to add the trace message to the string array below
    /// </summary>
    public enum SendMessageValidationCodes
    {
        SENDMESSAGE_SUCCESS,

        SENDMESSAGE_ERROR_INVALID_MSG_TYPE,
        SENDMESSAGE_ERROR_INVALID_MSG,
        SENDMESSAGE_ERROR_NON_EXPORTABLE,
        SENDMESSAGE_ERROR_REQUIRED_RECOMMENDED,
        SENDMESSAGE_ERROR_TITLEID,
        SENDMESSAGE_ERROR_RECIPIENTS,
        SENDSYSTEMMESSAGE_ERROR_INVALID_DESC,
        SENDMESSAGE_ERROR_DETAILS, //placeholder for details errors below since we raise one exception for them

        SENDMESSAGE_ERROR_DETAILS_SIZE,
        SENDMESSAGE_ERROR_DETAILS_PROPERTIES_SIZE,
        SENDMESSAGE_ERROR_DETAILS_PROPERTY_ID,
        SENDMESSAGE_ERROR_DETAILS_PROPERTY_ID_REPEATED,
        SENDMESSAGE_ERROR_DETAILS_PROPERTY_TYPE,
        SENDMESSAGE_ERROR_DETAILS_PROPERTY_TYPE_UNKNOWN,
        SENDMESSAGE_ERROR_DETAILS_PROPERTY_VAL_BOOL,
        SENDMESSAGE_ERROR_DETAILS_PROPERTY_VAL_OFFSET,
        SENDMESSAGE_ERROR_DETAILS_PROPERTY_OFFSET_OVERFLOW
    }
    
    internal class MessageWrapper
    {
        public MessageWrapper(SendMessageMsg msg) { m1 = msg; m2 = null; }
        public MessageWrapper(SendSystemMessageMsg msg) { m1 = null;  m2 = msg; }

        public byte bMessageType
        {
            get
            {
                return (m1 == null ? m2.bMessageType : m1.bMessageType);
            }
        }
        public ushort cbDetails
        {
            get
            {
                return (m1 == null ? m2.cbDetails : m1.cbDetails);
            }
        }
        public MessageDetails details
        {
            get
            {
                return (m1 == null ? m2.details : m1.details);
            }
        }
        public ushort wExpireMinutes
        {
            get
            {
                return (m1 == null ? m2.wExpireMinutes : m1.wExpireMinutes);
            }
            set
            {
                if (m1 == null)
                {
                    m2.wExpireMinutes = value;
                }else
                {
                    m1.wExpireMinutes = value;
                }
            }
        }

        public uint dwMessageFlags
        {
            get
            {
                return (m1 == null ? m2.dwMessageFlags : m1.dwMessageFlags);
            }
        }

        public SendMessageMsg m1;
        public SendSystemMessageMsg m2;
    }

    internal class BaseValidation
    {
        private const ushort MESSAGE_MAX_PROPCOUNT = 255;
        private const ushort MESSAGE_ERRORSTRING_DEFAULT_SIZE = 128;

        /// <summary>
        /// The below strings have to match the array above, DO NOT MESS THIS UP!
        /// </summary>
        public static string[] validationCodeFormatStringMap = 
        {
            "", //The first one is a success
            //The next set are strings returned in exceptions
            "Send{4}Message from {0}:{1} Bad message type ({2}){3}",
            "Send{5}Message from {0}:{1} Bad message flags ({2:8X} not in {3:8X}){4}",
            "Send{4}Message from {0}:{1} Non-exportable flag only allowed on TITLE_CUSTOM messages, type={2}{3}",
            "Send{4}Message from {0}:{1} Required and recommended flags only allowed on LIVE_MESSAGE messages, type={2}{3}",
            "Send{3}Message from {0}:{1} invalid title ID (0){2}",
            "Send{5}Message from {0}:{1} Number of recipients is too small or too large (0 < {2} <= {3}){4}",
            "SendSystemMessage from {0}:{1} Message description is not NULL-terminated",
            "Send{3}Message from {0}:{1} Message details are invalid{2}",
            //Remember that the following are only trace messages, you would normally NOT throw an exception for these
            "Details validation failed - cbDetails is too small or too large ({0} <= {1} <= {2})",
            "Details validation failed - Message contains too many properties ({0} > 256)",
            "Details validation failed - Message contains invalid prop ID (0)",
            "Details validation failed - Message contains prop ID {0} more than once",
            "Details validation failed - Message contains invalid prop type (0)",
            "Property validation failed - PropTag[{0:4X}] unknown property type",
            "Property validation failed - PropTag[{0:4X}] contains non-boolean byte data ({1:4X})",
            "Property validation failed - PropTag[{0:4X}] offset begins before previous property ends ({1} <= {2})",
            "Property validation failed - PropTag[{0:4X}] offset overflows message ({1} > {2})"
        };

        /// <summary>
        /// Validates the message expiration and type
        /// </summary>
        /// <param name="message"></param>
        /// <returns></returns>
        private static bool ValidateMessageType(MessageWrapper message)
        {
            if (MessagingUtil.IsValidMessageType(message.bMessageType))
            {
                if ((0 == message.wExpireMinutes) || (message.wExpireMinutes > MessagingUtil.GetMessageExpiration(message.bMessageType)))
                {
                    message.wExpireMinutes = MessagingUtil.GetMessageExpiration(message.bMessageType);
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// Base Validate for both System and Normal messages
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="message"></param>
        /// <returns></returns>
        public static SendMessageValidationCodes BaseValidate(MessageWrapper message)
        {
            if (!ValidateMessageType(message))
            {
                return SendMessageValidationCodes.SENDMESSAGE_ERROR_INVALID_MSG_TYPE;
            }
            if (0 != (message.dwMessageFlags & ~(MsgDefs.XONLINE_MSG_FLAGS_VALID_SEND_MASK)))
            {
                return SendMessageValidationCodes.SENDMESSAGE_ERROR_INVALID_MSG;
            }

            if (0 != (message.dwMessageFlags & MsgDefs.XONLINE_MSG_FLAG_NON_EXPORTABLE)
                && (MsgDefs.XONLINE_MSG_TYPE_TITLE_CUSTOM != message.bMessageType))
            {
                return SendMessageValidationCodes.SENDMESSAGE_ERROR_NON_EXPORTABLE;
            }
            return SendMessageValidationCodes.SENDMESSAGE_SUCCESS;
        }

        public static SendMessageValidationCodes TraceErrorAndReturn(SendMessageValidationCodes eCode, params object[] args)
        {
            Xom.Trace(XomAreaName.messagingfdLog,
                LogLevel.L_ERROR,
                validationCodeFormatStringMap[(int)eCode],
                args);
            return eCode;
        }

        /// <summary>
        /// Validate the details part of the message, both for System and Normal messages
        /// </summary>
        /// <param name="details"></param>
        /// <param name="cbDetails"></param>
        /// <returns></returns>
        public static SendMessageValidationCodes ValidateDetails(MessageDetails details, uint cbDetails)
        {
            if (cbDetails > MsgDefs.XONLINE_MAX_MESSAGE_DETAILS)
            {
                return TraceErrorAndReturn(SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_SIZE, 
                    0, cbDetails, MsgDefs.XONLINE_MAX_MESSAGE_DETAILS);
            }

            if (details.wPropCount > MESSAGE_MAX_PROPCOUNT)
            {
                return TraceErrorAndReturn(SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTIES_SIZE, 
                    details.wPropCount);
            }

            ushort nextOffset = 0;

            BitArray propMask = new BitArray(256);

            foreach (MessageProperty prop in details.rgProperties)
            {
                ushort offsetbase = (ushort)(details.Size() - details.cbData);
                if (0 == MsgDefs.XOnlineMessageGetPropId(prop.wPropTag))
                {
                    return TraceErrorAndReturn(SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_ID);
                }

                if (0 == MsgDefs.XOnlineMessageGetPropType(prop.wPropTag))
                {
                    return TraceErrorAndReturn(SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_TYPE);
                }

                if (propMask[(int)MsgDefs.XOnlineMessageGetPropId(prop.wPropTag)] == false)
                {
                    propMask[(int)MsgDefs.XOnlineMessageGetPropId(prop.wPropTag)] = true;
                }
                else
                {
                    return TraceErrorAndReturn(SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_ID_REPEATED, 
                        MsgDefs.XOnlineMessageGetPropId(prop.wPropTag));
                }

                //Check values that are not embedded in offset
                byte propType = MsgDefs.XOnlineMessageGetPropType(prop.wPropTag);
                //Only Bool needs special handling null,I1 and I2 are not needed
                if (propType != MsgDefs.XONLINE_MSG_PROP_TYPE_NULL &&
                    propType != MsgDefs.XONLINE_MSG_PROP_TYPE_I1 &&
                    propType != MsgDefs.XONLINE_MSG_PROP_TYPE_I2 &&
                    propType != MsgDefs.XONLINE_MSG_PROP_TYPE_BOOL)
                {
                    //Check if offsets are reasonable, these are updated once additional validation
                    //succeeds below
                    if (prop.wPropOffset != nextOffset)
                    {
                        return TraceErrorAndReturn(SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_VAL_OFFSET, 
                            propType, prop.wPropOffset, nextOffset);
                    }
                }

                try
                {
                    //In the following code I don't need to check for boundary condition overflow as the deserialization
                    //will take care of that
                    MemoryStream propStream = new MemoryStream(details.rgbData);
                    switch (propType)
                    {
                        case MsgDefs.XONLINE_MSG_PROP_TYPE_NULL:
                        case MsgDefs.XONLINE_MSG_PROP_TYPE_I1:
                        case MsgDefs.XONLINE_MSG_PROP_TYPE_I2:
                            break;
                        case MsgDefs.XONLINE_MSG_PROP_TYPE_BOOL:
                            if ((prop.wPropOffset >> 8) != 1 && (prop.wPropOffset >> 8) != 0)
                            {
                                return TraceErrorAndReturn(SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_VAL_BOOL, 
                                    propType, prop.wPropOffset);
                            }
                            break;
                        case MsgDefs.XONLINE_MSG_PROP_TYPE_I4:
                        case MsgDefs.XONLINE_MSG_PROP_TYPE_STRING_ID:
                            //The following may not be required if deserialization happens correctly.
                            if (offsetbase + prop.wPropOffset + sizeof(uint) > cbDetails)
                            {
                                return TraceErrorAndReturn(SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_OFFSET_OVERFLOW, 
                                    propType, offsetbase + prop.wPropOffset + sizeof(uint), cbDetails);
                            }
                            nextOffset = (ushort)(prop.wPropOffset + sizeof(uint));
                            break;
                        case MsgDefs.XONLINE_MSG_PROP_TYPE_I8:
                        case MsgDefs.XONLINE_MSG_PROP_TYPE_FILETIME:
                            //The following may not be required if deserialization happens correctly.
                            if (offsetbase + prop.wPropOffset + sizeof(ulong) > cbDetails)
                            {
                                return TraceErrorAndReturn(SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_OFFSET_OVERFLOW, 
                                    propType, offsetbase + prop.wPropOffset + sizeof(ulong), cbDetails);
                            }
                            nextOffset = (ushort)(prop.wPropOffset + sizeof(ulong));
                            break;
                        case MsgDefs.XONLINE_MSG_PROP_TYPE_STRING:
                            //Use MessageStringProperty
                            MessageStringProperty strProperty = new MessageStringProperty();
                            propStream.Seek(prop.wPropOffset, SeekOrigin.Begin);
                            strProperty.ReadStream(propStream);

                            //Update next offset
                            nextOffset = (ushort)(prop.wPropOffset + strProperty.Size());
                            break;
                        case MsgDefs.XONLINE_MSG_PROP_TYPE_BINARY:
                            //Use MessageBinaryProperty
                            MessageBinaryProperty binProperty = new MessageBinaryProperty();
                            propStream.Seek(prop.wPropOffset, SeekOrigin.Begin);
                            binProperty.ReadStream(propStream);

                            //Update next offset
                            nextOffset = (ushort)(prop.wPropOffset + binProperty.Size());
                            break;
                        case MsgDefs.XONLINE_MSG_PROP_TYPE_ATTACHMENT:
                            //Use MessageAttachmentProperty
                            MessageAttachmentProperty attProperty = new MessageAttachmentProperty();
                            propStream.Seek(prop.wPropOffset, SeekOrigin.Begin);
                            attProperty.ReadStream(propStream);

                            //Update next offset
                            nextOffset = (ushort)(prop.wPropOffset + attProperty.Size());
                            break;
                        default:
                            return TraceErrorAndReturn(SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_TYPE_UNKNOWN, 
                                propType);
                    }
                }
                catch (XRLException /*ex*/)
                {
                    //Code above this function will rewrap the exception
                    //We lose the XRL exception but make it more meaningful above...
                    return SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS;
                }
            }
            System.Diagnostics.Debug.Assert((nextOffset == details.cbData));
            return SendMessageValidationCodes.SENDMESSAGE_SUCCESS;
        }

        public static StringBuilder GetExceptionString(SendMessageValidationCodes code, MessageWrapper message, string tag, string suffix)
        {
            //Pre allocate a 128 character buffer
            StringBuilder builder = new StringBuilder(MESSAGE_ERRORSTRING_DEFAULT_SIZE);
            switch (code)
            {
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_INVALID_MSG_TYPE:
                    builder.AppendFormat(validationCodeFormatStringMap[(int)code],
                        SGInfo.Current.ClientIP,
                        SGInfo.Current.ClientPort,
                        message.bMessageType,
                        suffix,
                        tag
                        );
                    break;
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_INVALID_MSG:
                    builder.AppendFormat(validationCodeFormatStringMap[(int)code],
                        SGInfo.Current.ClientIP,
                        SGInfo.Current.ClientPort,
                        message.dwMessageFlags,
                        MsgDefs.XONLINE_MSG_FLAGS_VALID_SEND_MASK,
                        suffix,
                        tag
                        );
                    break;
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_NON_EXPORTABLE:
                    builder.AppendFormat(validationCodeFormatStringMap[(int)code],
                        SGInfo.Current.ClientIP,
                        SGInfo.Current.ClientPort,
                        message.bMessageType,
                        suffix,
                        tag
                        );
                    break;
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_REQUIRED_RECOMMENDED:
                    builder.AppendFormat(validationCodeFormatStringMap[(int)code],
                        SGInfo.Current.ClientIP,
                        SGInfo.Current.ClientPort,
                        message.bMessageType,
                        suffix,
                        tag
                        );
                    break;
                case SendMessageValidationCodes.SENDSYSTEMMESSAGE_ERROR_INVALID_DESC:
                    builder.AppendFormat(validationCodeFormatStringMap[(int)code],
                        SGInfo.Current.ClientIP,
                        SGInfo.Current.ClientPort
                        );
                    break;
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS:
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_SIZE:
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTIES_SIZE:
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_ID:
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_TYPE:
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_TYPE_UNKNOWN:
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_VAL_BOOL:
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_VAL_OFFSET:
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_OFFSET_OVERFLOW:
                case SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS_PROPERTY_ID_REPEATED:
                    //Notice us eating other return codes with the details placeholder error string.
                    builder.AppendFormat(validationCodeFormatStringMap[(int)SendMessageValidationCodes.SENDMESSAGE_ERROR_DETAILS],
                        SGInfo.Current.ClientIP,
                        SGInfo.Current.ClientPort,
                        suffix,
                        tag);
                    break;
                default:
                    //Default codepath returns success
                    return null;
            }
            return builder;
        }
    }

    internal static class SendMessageValidation
    {
        /// <summary>
        /// The non exception based validation method
        /// </summary>
        /// <param name="message">The message object to validate</param>
        /// <returns>Sendmessage validation return code enum</returns>
        public static SendMessageValidationCodes Validate(SendMessageMsg message)
        {
            SendMessageValidationCodes ret = BaseValidation.BaseValidate(new MessageWrapper(message));
            if (ret == SendMessageValidationCodes.SENDMESSAGE_SUCCESS)
            {
                if (0 != (message.dwMessageFlags & (MsgDefs.XONLINE_MSG_FLAG_REQUIRED | MsgDefs.XONLINE_MSG_FLAG_RECOMMENDED))
                    && (MsgDefs.XONLINE_MSG_TYPE_LIVE_MESSAGE != message.bMessageType))
                {
                    return SendMessageValidationCodes.SENDMESSAGE_ERROR_REQUIRED_RECOMMENDED;
                }

                if (0 == message.dwSenderTitleID)
                {
                    return SendMessageValidationCodes.SENDMESSAGE_ERROR_TITLEID;
                }

                if (0 == message.cRecipients || message.cRecipients > MsgDefs.XONLINE_MAX_MESSAGE_RECIPIENTS)
                {
                    return SendMessageValidationCodes.SENDMESSAGE_ERROR_RECIPIENTS;
                }

                if (0 != message.cbDetails)
                {
                    ret = BaseValidation.ValidateDetails(message.details, message.cbDetails);
                }
            }
            return ret;
        }

        /// <summary>
        /// An exception based validation method, throws only 1 exception type 
        /// with appropriate string message
        /// </summary>
        /// <param name="message">The message object to validate</param>
        public static void ValidateWithException(SendMessageMsg message)
        {
            SendMessageValidationCodes code = SendMessageValidation.Validate(message);
            //Pre allocate a 128 character buffer
            string suffix = string.Format(", title={0}", (TitleId)message.dwSenderTitleID);
            StringBuilder builder = BaseValidation.GetExceptionString(code, new MessageWrapper(message), "", suffix);
            if (null != builder)
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_SENDMESSAGE_INVALID_MESSAGE, builder.ToString());
            }
            else
            {
                builder = new StringBuilder();
                switch (code)
                {
                    case SendMessageValidationCodes.SENDMESSAGE_ERROR_TITLEID:
                        builder.AppendFormat(BaseValidation.validationCodeFormatStringMap[(int)code],
                            SGInfo.Current.ClientIP,
                            SGInfo.Current.ClientPort,
                            suffix,
                            ""
                            );
                        break;
                    case SendMessageValidationCodes.SENDMESSAGE_ERROR_RECIPIENTS:
                        builder.AppendFormat(BaseValidation.validationCodeFormatStringMap[(int)code],
                            SGInfo.Current.ClientIP,
                            SGInfo.Current.ClientPort,
                            message.cRecipients,
                            MsgDefs.XONLINE_MAX_MESSAGE_RECIPIENTS,
                            suffix,
                            ""
                            );
                        break;
                    default:
                        return;
                }
            }
            throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_SENDMESSAGE_INVALID_MESSAGE, builder.ToString());
        }
    }

    internal static class SendSystemMessageValidation
    {
        private const ushort XMSG_SYSTEM_MESSAGE_DESCRIPTION_LEN = 64;
        /// <summary>
        /// The non exception based validation method
        /// </summary>
        /// <param name="message">The message object to validate</param>
        /// <returns>Sendmessage validation return code enum</returns>
        public static SendMessageValidationCodes Validate(SendSystemMessageMsg message)
        {
            SendMessageValidationCodes ret = BaseValidation.BaseValidate(new MessageWrapper(message));

            if (0 != message.cbDetails)
            {
                ret = BaseValidation.ValidateDetails(message.details, message.cbDetails);
            }

            if (message.szDescription.Length > (XMSG_SYSTEM_MESSAGE_DESCRIPTION_LEN - 1))
            {
                ret = SendMessageValidationCodes.SENDSYSTEMMESSAGE_ERROR_INVALID_DESC;
            }

            return ret;
        }

        /// <summary>
        /// An exception based validation method, throws only 1 exception type 
        /// with appropriate string message
        /// </summary>
        /// <param name="message">The message object to validate</param>
        public static void ValidateWithException(SendSystemMessageMsg message)
        {
            SendMessageValidationCodes code = Validate(message);
            //Pre allocate a 128 character buffer
            string suffix = "";
            StringBuilder builder = BaseValidation.GetExceptionString(code, new MessageWrapper(message), "System", suffix);
            if (null != builder)
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_SENDSYSTEMMESSAGE_INVALID_MESSAGE, builder.ToString());
            }
        }
    }
}

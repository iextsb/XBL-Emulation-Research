/*==========================================================================;
 *
 *  xonline.h -- This module defines the XBox Live APIs
 *
 *  Copyright (C) Microsoft Corporation.  All Rights Reserved.
 *
 ***************************************************************************/

#ifndef __XONLINE__
#define __XONLINE__

#ifdef __cplusplus
extern "C" {
#endif

//@@BEGIN_MSINTERNAL
//@@END_MSINTERNAL

//
// XOnline Error Codes
//

#define FACILITY_XONLINE                                21

// Generic Errors                                       = 0x80150XXX
#define XONLINE_E_OVERFLOW                              _HRESULT_TYPEDEF_(0x80150001L)
#define XONLINE_E_NO_SESSION                            _HRESULT_TYPEDEF_(0x80150002L)
#define XONLINE_E_USER_NOT_LOGGED_ON                    _HRESULT_TYPEDEF_(0x80150003L)
#define XONLINE_E_NO_GUEST_ACCESS                       _HRESULT_TYPEDEF_(0x80150004L)
#define XONLINE_E_NOT_INITIALIZED                       _HRESULT_TYPEDEF_(0x80150005L)
#define XONLINE_E_NO_USER                               _HRESULT_TYPEDEF_(0x80150006L)
#define XONLINE_E_INTERNAL_ERROR                        _HRESULT_TYPEDEF_(0x80150007L)
#define XONLINE_E_OUT_OF_MEMORY                         _HRESULT_TYPEDEF_(0x80150008L)
#define XONLINE_E_TASK_BUSY                             _HRESULT_TYPEDEF_(0x80150009L)
#define XONLINE_E_SERVER_ERROR                          _HRESULT_TYPEDEF_(0x8015000AL)
#define XONLINE_E_IO_ERROR                              _HRESULT_TYPEDEF_(0x8015000BL)
#define XONLINE_E_BAD_CONTENT_TYPE                      _HRESULT_TYPEDEF_(0x8015000CL)
#define XONLINE_E_USER_NOT_PRESENT                      _HRESULT_TYPEDEF_(0x8015000DL)
#define XONLINE_E_PROTOCOL_MISMATCH                     _HRESULT_TYPEDEF_(0x8015000EL)
#define XONLINE_E_INVALID_SERVICE_ID                    _HRESULT_TYPEDEF_(0x8015000FL)
#define XONLINE_E_INVALID_REQUEST                       _HRESULT_TYPEDEF_(0x80150010L)
#define XONLINE_E_TASK_THROTTLED                        _HRESULT_TYPEDEF_(0x80150011L)
#define XONLINE_E_TASK_ABORTED_BY_DUPLICATE             _HRESULT_TYPEDEF_(0x80150012L)
#define XONLINE_E_INVALID_TITLE_ID                      _HRESULT_TYPEDEF_(0x80150013L)
#define XONLINE_E_SERVER_CONFIG_ERROR                   _HRESULT_TYPEDEF_(0x80150014L)
#define XONLINE_E_END_OF_STREAM                         _HRESULT_TYPEDEF_(0x80150015L)


// Failures from XOnlineLogon                           = 0x801510XX
#define XONLINE_E_LOGON_NO_NETWORK_CONNECTION           _HRESULT_TYPEDEF_(0x80151000L)

// XOnlineLogon task successful return states
#define XONLINE_S_LOGON_CONNECTION_ESTABLISHED          _HRESULT_TYPEDEF_(0x001510F0L)

// XOnlineLogon task failure return values
#define XONLINE_E_LOGON_CANNOT_ACCESS_SERVICE           _HRESULT_TYPEDEF_(0x80151001L)
#define XONLINE_E_LOGON_UPDATE_REQUIRED                 _HRESULT_TYPEDEF_(0x80151002L)
#define XONLINE_E_LOGON_SERVERS_TOO_BUSY                _HRESULT_TYPEDEF_(0x80151003L)
#define XONLINE_E_LOGON_CONNECTION_LOST                 _HRESULT_TYPEDEF_(0x80151004L)
#define XONLINE_E_LOGON_KICKED_BY_DUPLICATE_LOGON       _HRESULT_TYPEDEF_(0x80151005L)
#define XONLINE_E_LOGON_INVALID_USER                    _HRESULT_TYPEDEF_(0x80151006L)
#define XONLINE_E_LOGON_FLASH_UPDATE_REQUIRED           _HRESULT_TYPEDEF_(0x80151007L)
#define XONLINE_E_LOGON_TITLE_ACTIVATION_REQUIRED       _HRESULT_TYPEDEF_(0x80151008L)
#define XONLINE_E_LOGON_USER_TITLE_ACTIVATION_REQUIRED  _HRESULT_TYPEDEF_(0x80151009L)
#define XONLINE_E_LOGON_OTHER_TITLE_ACTIVATED           _HRESULT_TYPEDEF_(0x8015100AL)
#define XONLINE_E_LOGON_SG_CONNECTION_TERMINATED        _HRESULT_TYPEDEF_(0x8015100BL)
#define XONLINE_E_LOGON_SG_CONNECTION_TIMEDOUT          _HRESULT_TYPEDEF_(0x8015100CL)
#define XONLINE_E_LOGON_SG_CONNECTION_RESET             _HRESULT_TYPEDEF_(0x8015100DL)
#define XONLINE_E_LOGON_SG_CONNECTION_FAILED            _HRESULT_TYPEDEF_(0x8015100EL)
#define XONLINE_E_LOGON_USER_NOT_TRUSTED                _HRESULT_TYPEDEF_(0x8015100FL)
#define XONLINE_E_LOGON_USER_RPS_EXPIRED                _HRESULT_TYPEDEF_(0x80151010L)
#define XONLINE_E_LOGON_PPLOGIN_PASSWORD_PROBLEM        _HRESULT_TYPEDEF_(0x80151011L)
#define XONLINE_E_LOGON_PPLOGIN_VERIFICATION_REQUIRED   _HRESULT_TYPEDEF_(0x80151012L)
#define XONLINE_E_LOGON_USER_UNKNOWN_TRUST              _HRESULT_TYPEDEF_(0x80151013L)
#define XONLINE_E_LOGON_PPLOGIN_MISMATCH                _HRESULT_TYPEDEF_(0x80151014L)
#define XONLINE_E_LOGON_SETTINGS_SYNC_FAILED            _HRESULT_TYPEDEF_(0x80151015L)
#define XONLINE_E_LOGON_SETTINGS_SYNC_CONFLICT          _HRESULT_TYPEDEF_(0x80151016L)
#define XONLINE_E_LOGON_BLOCKED_BY_CURFEW               _HRESULT_TYPEDEF_(0x80151017L)

// Failures from XOnlineSilentLogon
#define XONLINE_E_SILENT_LOGON_DISABLED                 _HRESULT_TYPEDEF_(0x80151080L)
#define XONLINE_E_SILENT_LOGON_NO_ACCOUNTS              _HRESULT_TYPEDEF_(0x80151081L)
#define XONLINE_E_SILENT_LOGON_PASSCODE_REQUIRED        _HRESULT_TYPEDEF_(0x80151082L)

// Service errors after XOnlineLogon task completion    = 0x801511XX
#define XONLINE_E_LOGON_SERVICE_NOT_REQUESTED           _HRESULT_TYPEDEF_(0x80151100L)
#define XONLINE_E_LOGON_SERVICE_NOT_AUTHORIZED          _HRESULT_TYPEDEF_(0x80151101L)
#define XONLINE_E_LOGON_SERVICE_TEMPORARILY_UNAVAILABLE _HRESULT_TYPEDEF_(0x80151102L)

// User warnings after XOnlineLogon task completion     = 0x801512XX
#define XONLINE_S_LOGON_USER_HAS_MESSAGE                _HRESULT_TYPEDEF_(0x001512F0L)
//@@BEGIN_MSINTERNAL
#define XONLINE_S_LOGON_USER_MESSAGE_ENUMERATION_NEEDED _HRESULT_TYPEDEF_(0x001512F1L)
//@@END_MSINTERNAL

// User errors after XOnlineLogon task completion
#define XONLINE_E_LOGON_USER_ACCOUNT_REQUIRES_MANAGEMENT _HRESULT_TYPEDEF_(0x80151200L)

// XOnlineChangeLogonUsers task successful return states = 0x801513XX
#define XONLINE_S_LOGON_COMMIT_USER_CHANGE              _HRESULT_TYPEDEF_(0x001513F0L)
#define XONLINE_S_LOGON_USER_CHANGE_COMPLETE            _HRESULT_TYPEDEF_(0x001513F1L)

// XOnlineChangeLogonUsers task failure return values
#define XONLINE_E_LOGON_CHANGE_USER_FAILED              _HRESULT_TYPEDEF_(0x80151300L)

// Other generic auth related errors                    = 0x801518XX
#define XONLINE_E_LOGON_MU_NOT_MOUNTED                  _HRESULT_TYPEDEF_(0x80151800L)
#define XONLINE_E_LOGON_MU_IO_ERROR                     _HRESULT_TYPEDEF_(0x80151801L)
#define XONLINE_E_LOGON_NOT_LOGGED_ON                   _HRESULT_TYPEDEF_(0x80151802L)


// Errors returned by Presence/Notification             = 0x801520XX
#define XONLINE_E_NOTIFICATION_SERVER_BUSY              _HRESULT_TYPEDEF_(0x80152001L)
#define XONLINE_E_NOTIFICATION_LIST_FULL                _HRESULT_TYPEDEF_(0x80152002L)
#define XONLINE_E_NOTIFICATION_BLOCKED                  _HRESULT_TYPEDEF_(0x80152003L)
#define XONLINE_E_NOTIFICATION_FRIEND_PENDING           _HRESULT_TYPEDEF_(0x80152004L)
#define XONLINE_E_NOTIFICATION_FLUSH_TICKETS            _HRESULT_TYPEDEF_(0x80152005L)
#define XONLINE_E_NOTIFICATION_TOO_MANY_REQUESTS        _HRESULT_TYPEDEF_(0x80152006L)
#define XONLINE_E_NOTIFICATION_USER_ALREADY_EXISTS      _HRESULT_TYPEDEF_(0x80152007L)
#define XONLINE_E_NOTIFICATION_USER_NOT_FOUND           _HRESULT_TYPEDEF_(0x80152008L)
#define XONLINE_E_NOTIFICATION_OTHER_LIST_FULL          _HRESULT_TYPEDEF_(0x80152009L)
#define XONLINE_E_NOTIFICATION_SELF                     _HRESULT_TYPEDEF_(0x8015200AL)
#define XONLINE_E_NOTIFICATION_SAME_TITLE               _HRESULT_TYPEDEF_(0x8015200BL)
#define XONLINE_E_NOTIFICATION_NO_TASK                  _HRESULT_TYPEDEF_(0x8015200CL)
#define XONLINE_E_NOTIFICATION_NO_DATA                  _HRESULT_TYPEDEF_(0x8015200DL)
#define XONLINE_E_PRESENCE_USER_MIGRATED                _HRESULT_TYPEDEF_(0x8015200EL)
#define XONLINE_E_PRESENCE_DEFER_REQUEST                _HRESULT_TYPEDEF_(0x8015200FL)

#define XONLINE_S_NOTIFICATION_NO_PEER_SUBSCRIBE        _HRESULT_TYPEDEF_(0x0015200EL)

// Errors returned by teams                             = 0x801521XX
#define XONLINE_E_TEAMS_SERVER_BUSY                     _HRESULT_TYPEDEF_(0x80152100L)
#define XONLINE_E_TEAMS_TEAM_FULL                       _HRESULT_TYPEDEF_(0x80152101L)
#define XONLINE_E_TEAMS_MEMBER_PENDING                  _HRESULT_TYPEDEF_(0x80152102L)
#define XONLINE_E_TEAMS_TOO_MANY_REQUESTS               _HRESULT_TYPEDEF_(0x80152103L)
#define XONLINE_E_TEAMS_USER_ALREADY_EXISTS             _HRESULT_TYPEDEF_(0x80152104L)
#define XONLINE_E_TEAMS_USER_NOT_FOUND                  _HRESULT_TYPEDEF_(0x80152105L)
#define XONLINE_E_TEAMS_USER_TEAMS_FULL                 _HRESULT_TYPEDEF_(0x80152106L)
#define XONLINE_E_TEAMS_SELF                            _HRESULT_TYPEDEF_(0x80152107L)
#define XONLINE_E_TEAMS_NO_TASK                         _HRESULT_TYPEDEF_(0x80152108L)
#define XONLINE_E_TEAMS_TOO_MANY_TEAMS                  _HRESULT_TYPEDEF_(0x80152109L)
#define XONLINE_E_TEAMS_TEAM_ALREADY_EXISTS             _HRESULT_TYPEDEF_(0x8015210AL)
#define XONLINE_E_TEAMS_TEAM_NOT_FOUND                  _HRESULT_TYPEDEF_(0x8015210BL)
#define XONLINE_E_TEAMS_INSUFFICIENT_PRIVILEGES         _HRESULT_TYPEDEF_(0x8015210CL)
#define XONLINE_E_TEAMS_NAME_CONTAINS_BAD_WORDS         _HRESULT_TYPEDEF_(0x8015210DL)
#define XONLINE_E_TEAMS_DESCRIPTION_CONTAINS_BAD_WORDS  _HRESULT_TYPEDEF_(0x8015210EL)
#define XONLINE_E_TEAMS_MOTTO_CONTAINS_BAD_WORDS        _HRESULT_TYPEDEF_(0x8015210FL)
#define XONLINE_E_TEAMS_URL_CONTAINS_BAD_WORDS          _HRESULT_TYPEDEF_(0x80152110L)
#define XONLINE_E_TEAMS_NOT_A_MEMBER                    _HRESULT_TYPEDEF_(0x80152111L)
#define XONLINE_E_TEAMS_NO_ADMIN                        _HRESULT_TYPEDEF_(0x80152112L)

// Errors returned by offering service                  = 0x801530XX + 0x801531XX
#define XONLINE_S_OFFERING_NEW_CONTENT                  _HRESULT_TYPEDEF_(0x00153101L)  // new content is available
#define XONLINE_S_OFFERING_NO_NEW_CONTENT               _HRESULT_TYPEDEF_(0x00153102L)  // no new content is available
#define XONLINE_E_OFFERING_BAD_REQUEST                  _HRESULT_TYPEDEF_(0x80153001L)  // server received incorrectly formatted request
#define XONLINE_E_OFFERING_INVALID_USER                 _HRESULT_TYPEDEF_(0x80153002L)  // cannot find account for this user
#define XONLINE_E_OFFERING_INVALID_OFFER_ID             _HRESULT_TYPEDEF_(0x80153003L)  // offer does not exist
#define XONLINE_E_OFFERING_INELIGIBLE_FOR_OFFER         _HRESULT_TYPEDEF_(0x80153004L)  // )] private /title not allowed to purchase offer
#define XONLINE_E_OFFERING_OFFER_EXPIRED                _HRESULT_TYPEDEF_(0x80153005L)  // offer no longer available
#define XONLINE_E_OFFERING_SERVICE_UNREACHABLE          _HRESULT_TYPEDEF_(0x80153006L)  // apparent connectivity problems
#define XONLINE_E_OFFERING_PURCHASE_BLOCKED             _HRESULT_TYPEDEF_(0x80153007L)  // this user is not allowed to make purchases
#define XONLINE_E_OFFERING_PURCHASE_DENIED              _HRESULT_TYPEDEF_(0x80153008L)  // this user's payment is denied by billing provider
#define XONLINE_E_OFFERING_BILLING_SERVER_ERROR         _HRESULT_TYPEDEF_(0x80153009L)  // nonspecific billing provider error
#define XONLINE_E_OFFERING_OFFER_NOT_CANCELABLE         _HRESULT_TYPEDEF_(0x8015300AL)  // either this offer doesn't exist, or it's marked as un-cancelable
#define XONLINE_E_OFFERING_NOTHING_TO_CANCEL            _HRESULT_TYPEDEF_(0x8015300BL)  // this user doesn't have one of these anyways
#define XONLINE_E_OFFERING_ALREADY_OWN_MAX              _HRESULT_TYPEDEF_(0x8015300CL)  // this user already owns the maximum allowed
#define XONLINE_E_OFFERING_NO_CHARGE                    _HRESULT_TYPEDEF_(0x8015300DL)  // this is a free offer; no purchase is necessary
#define XONLINE_E_OFFERING_PERMISSION_DENIED            _HRESULT_TYPEDEF_(0x8015300EL)  // permission denied
#define XONLINE_E_OFFERING_NAME_TAKEN                   _HRESULT_TYPEDEF_(0x8015300FL)  // Name given to XOnlineVerifyNickname is taken (dosen't vet)
#define XONLINE_E_OFFERING_UNKNOWN_OFFER_TYPE           _HRESULT_TYPEDEF_(0x8015301AL)  // Unknown offer type
#define XONLINE_E_OFFERING_PAYMENT_TYPE                 _HRESULT_TYPEDEF_(0x8015301BL)  // Unknown payment type

//  Errors returned by xcbk service                     = 0x801535XX

//  Errors returned by uacs service                     = 0x801540XX

#define XONLINE_E_ACCOUNTS_USER_GET_ACCOUNT_INFO_ERROR  _HRESULT_TYPEDEF_(0x80154098L) // non-specific (catch all) api error
#define XONLINE_E_ACCOUNTS_USER_OPTED_OUT               _HRESULT_TYPEDEF_(0x80154099L)

// Errors returned by Notification                      = 0x801550XX
#define XONLINE_E_NOTIFICATION_BAD_CONTENT_TYPE         _HRESULT_TYPEDEF_(0x80155000L)
#define XONLINE_E_NOTIFICATION_REQUEST_TOO_SMALL        _HRESULT_TYPEDEF_(0x80155001L)
#define XONLINE_E_NOTIFICATION_INVALID_MESSAGE_TYPE     _HRESULT_TYPEDEF_(0x80155002L)
#define XONLINE_E_NOTIFICATION_NO_ADDRESS               _HRESULT_TYPEDEF_(0x80155003L)
#define XONLINE_E_NOTIFICATION_INVALID_PUID             _HRESULT_TYPEDEF_(0x80155004L)
#define XONLINE_E_NOTIFICATION_NO_CONNECTION            _HRESULT_TYPEDEF_(0x80155005L)
#define XONLINE_E_NOTIFICATION_SEND_FAILED              _HRESULT_TYPEDEF_(0x80155006L)
#define XONLINE_E_NOTIFICATION_RECV_FAILED              _HRESULT_TYPEDEF_(0x80155007L)
#define XONLINE_E_NOTIFICATION_MESSAGE_TRUNCATED        _HRESULT_TYPEDEF_(0x80155008L)
#define XONLINE_E_NOTIFICATION_INVALID_TITLE_ID         _HRESULT_TYPEDEF_(0x80155009L)

// Errors returned by Messages                          = 0x80155AXX
#define XONLINE_E_MESSAGE_INVALID_MESSAGE_ID            _HRESULT_TYPEDEF_(0x80155A01L)  // the specified message was not found
#define XONLINE_E_MESSAGE_PROPERTY_DOWNLOAD_REQUIRED    _HRESULT_TYPEDEF_(0x80155A02L)  // the property was too large to fit into the details block, it must be retrieved separately using XOnlineMessageDownloadAttachmentxxx
#define XONLINE_E_MESSAGE_PROPERTY_NOT_FOUND            _HRESULT_TYPEDEF_(0x80155A03L)  // the specified property tag was not found
#define XONLINE_E_MESSAGE_NO_VALID_SENDS_TO_REVOKE      _HRESULT_TYPEDEF_(0x80155A04L)  // no valid sends to revoke were found
#define XONLINE_E_MESSAGE_NO_MESSAGE_DETAILS            _HRESULT_TYPEDEF_(0x80155A05L)  // the specified message does not have any details
#define XONLINE_E_MESSAGE_INVALID_TITLE_ID              _HRESULT_TYPEDEF_(0x80155A06L)  // an invalid title ID was specified
#define XONLINE_E_MESSAGE_SENDER_BLOCKED                _HRESULT_TYPEDEF_(0x80155A07L)  // a send failed because the recipient has blocked the sender
#define XONLINE_E_MESSAGE_MAX_DETAILS_SIZE_EXCEEDED     _HRESULT_TYPEDEF_(0x80155A08L)  // the property couldn't be added because the maximum details size would be exceeded
#define XONLINE_E_MESSAGE_INVALID_MESSAGE_TYPE          _HRESULT_TYPEDEF_(0x80155A09L)
#define XONLINE_E_MESSAGE_USER_OPTED_OUT                _HRESULT_TYPEDEF_(0x80155A0AL)  // a send failed because the message is marketing and the recipient has opted-out for the sending title
#define XONLINE_E_MESSAGE_INSUFFICIENT_PRIVILEGES       _HRESULT_TYPEDEF_(0x80155A0BL)  // the sender does not have permissions to send this message
#define XONLINE_E_MESSAGE_UNDELIVERABLE                 _HRESULT_TYPEDEF_(0x80155A0CL)  // the recipient does not have permissions to receive this message
#define XONLINE_E_MESSAGE_THROTTLED                     _HRESULT_TYPEDEF_(0x80155A0DL)  // the sender has sent too many messages today.
// Success codes returned by Messages                   = 0x00155AXX
#define XONLINE_S_MESSAGE_PENDING_SYNC                  _HRESULT_TYPEDEF_(0x00155A01L)  // updated message list is currently being retrieved (after logon or disabling summary refresh), returned results may be out of date


//  Errors returned by matchmaking                      = 0x801551XX
#define XONLINE_E_MATCH_INVALID_SESSION_ID              _HRESULT_TYPEDEF_(0x80155100L)  // specified session id does not exist
#define XONLINE_E_MATCH_INVALID_TITLE_ID                _HRESULT_TYPEDEF_(0x80155101L)  // specified title id is zero, or does not exist
#define XONLINE_E_MATCH_INVALID_DATA_TYPE               _HRESULT_TYPEDEF_(0x80155102L)  // attribute ID or parameter type specifies an invalid data type
#define XONLINE_E_MATCH_REQUEST_TOO_SMALL               _HRESULT_TYPEDEF_(0x80155103L)  // the request did not meet the minimum length for a valid request
#define XONLINE_E_MATCH_REQUEST_TRUNCATED               _HRESULT_TYPEDEF_(0x80155104L)  // the self described length is greater than the actual buffer size
#define XONLINE_E_MATCH_INVALID_SEARCH_REQ              _HRESULT_TYPEDEF_(0x80155105L)  // the search request was invalid
#define XONLINE_E_MATCH_INVALID_OFFSET                  _HRESULT_TYPEDEF_(0x80155106L)  // one of the attribute/parameter offsets in the request was invalid.  Will be followed by the zero based offset number.
#define XONLINE_E_MATCH_INVALID_ATTR_TYPE               _HRESULT_TYPEDEF_(0x80155107L)  // the attribute type was something other than user or session
#define XONLINE_E_MATCH_INVALID_VERSION                 _HRESULT_TYPEDEF_(0x80155108L)  // bad protocol version in request
#define XONLINE_E_MATCH_OVERFLOW                        _HRESULT_TYPEDEF_(0x80155109L)  // an attribute or parameter flowed past the end of the request
#define XONLINE_E_MATCH_INVALID_RESULT_COL              _HRESULT_TYPEDEF_(0x8015510AL)  // referenced stored procedure returned a column with an unsupported data type
#define XONLINE_E_MATCH_INVALID_STRING                  _HRESULT_TYPEDEF_(0x8015510BL)  // string with length-prefix of zero, or string with no terminating null
#define XONLINE_E_MATCH_STRING_TOO_LONG                 _HRESULT_TYPEDEF_(0x8015510CL)  // string exceeded 400 characters
#define XONLINE_E_MATCH_BLOB_TOO_LONG                   _HRESULT_TYPEDEF_(0x8015510DL)  // blob exceeded 800 bytes
#define XONLINE_E_MATCH_INVALID_ATTRIBUTE_ID            _HRESULT_TYPEDEF_(0x80155110L)  // attribute id is invalid
#define XONLINE_E_MATCH_SESSION_ALREADY_EXISTS          _HRESULT_TYPEDEF_(0x80155112L)  // session id already exists in the db
#define XONLINE_E_MATCH_CRITICAL_DB_ERR                 _HRESULT_TYPEDEF_(0x80155115L)  // critical error in db
#define XONLINE_E_MATCH_NOT_ENOUGH_COLUMNS              _HRESULT_TYPEDEF_(0x80155116L)  // search result set had too few columns
#define XONLINE_E_MATCH_PERMISSION_DENIED               _HRESULT_TYPEDEF_(0x80155117L)  // incorrect permissions set on search sp
#define XONLINE_E_MATCH_INVALID_PART_SCHEME             _HRESULT_TYPEDEF_(0x80155118L)  // title specified an invalid partitioning scheme
#define XONLINE_E_MATCH_INVALID_PARAM                   _HRESULT_TYPEDEF_(0x80155119L)  // bad parameter passed to sp
#define XONLINE_E_MATCH_DATA_TYPE_MISMATCH              _HRESULT_TYPEDEF_(0x8015511DL)  // data type specified in attr id did not match type of attr being set
#define XONLINE_E_MATCH_SERVER_ERROR                    _HRESULT_TYPEDEF_(0x8015511EL)  // error on server not correctable by client
#define XONLINE_E_MATCH_NO_USERS                        _HRESULT_TYPEDEF_(0x8015511FL)  // no authenticated users in search request.
#define XONLINE_E_MATCH_INVALID_BLOB                    _HRESULT_TYPEDEF_(0x80155120L)  // invalid blob attribute
#define XONLINE_E_MATCH_TOO_MANY_USERS                  _HRESULT_TYPEDEF_(0x80155121L)  // too many users in search request
#define XONLINE_E_MATCH_INVALID_FLAGS                   _HRESULT_TYPEDEF_(0x80155122L)  // invalid flags were specified in a search request
#define XONLINE_E_MATCH_PARAM_MISSING                   _HRESULT_TYPEDEF_(0x80155123L)  // required parameter not passed to sp
#define XONLINE_E_MATCH_TOO_MANY_PARAM                  _HRESULT_TYPEDEF_(0x80155124L)  // too many paramters passed to sp
#define XONLINE_E_MATCH_DUPLICATE_PARAM                 _HRESULT_TYPEDEF_(0x80155125L)  // a paramter was passed to twice to a search procedure

//  Errors returned by session APIs                     = 0x801552XX
#define XONLINE_E_SESSION_NOT_FOUND                     _HRESULT_TYPEDEF_(0x80155200L)  // specified session id does not exist
#define XONLINE_E_SESSION_INSUFFICIENT_PRIVILEGES       _HRESULT_TYPEDEF_(0x80155201L)  // the requester does not have permissions to perform this operation

// Errors returned by uodb procs                        = 0x801560XX
#define XONLINE_E_UODB_KEY_ALREADY_EXISTS               _HRESULT_TYPEDEF_(0x80156000L)  // service key already exists when attempting to insert key

// Errors returned by Query service                     = 0x801561XX
#define XONLINE_E_QUERY_QUOTA_FULL                      _HRESULT_TYPEDEF_(0x80156101L)  // this user or team's quota for the dataset is full.  you must remove an entity first.
#define XONLINE_E_QUERY_ENTITY_NOT_FOUND                _HRESULT_TYPEDEF_(0x80156102L)  // the requested entity didn't exist in the provided dataset.
#define XONLINE_E_QUERY_PERMISSION_DENIED               _HRESULT_TYPEDEF_(0x80156103L)  // the user tried to update or delete an entity that he didn't own.
#define XONLINE_E_QUERY_ATTRIBUTE_TOO_LONG              _HRESULT_TYPEDEF_(0x80156104L)  // attribute passed exceeds schema definition
#define XONLINE_E_QUERY_UNEXPECTED_ATTRIBUTE            _HRESULT_TYPEDEF_(0x80156105L)  // attribute passed was a bad param for the database operation
#define XONLINE_E_QUERY_INVALID_ACTION                  _HRESULT_TYPEDEF_(0x80156107L)  // the specified action (or dataset) doesn't have a select action associated with it.
#define XONLINE_E_QUERY_SPEC_COUNT_MISMATCH             _HRESULT_TYPEDEF_(0x80156108L)  // the provided number of QUERY_ATTRIBUTE_SPECs doesn't match the number returned by the procedure
#define XONLINE_E_QUERY_DATASET_NOT_FOUND               _HRESULT_TYPEDEF_(0x80156109L)  // The specified dataset id was not found.
#define XONLINE_E_QUERY_PROCEDURE_NOT_FOUND             _HRESULT_TYPEDEF_(0x8015610AL)  // The specified proc index was not found.
#define XONLINE_E_QUERY_DUPLICATE_ENTRY                 _HRESULT_TYPEDEF_(0x8015610BL)  // An entry already exists that conflicts with the unique data index specified for this dataset
#define XONLINE_E_QUERY_RETRY                           _HRESULT_TYPEDEF_(0x8015610CL)  // An error occurred in the database requiring a retry


// Errors returned by Competitions service              = 0x801562XX
#define XONLINE_E_COMP_ACCESS_DENIED                    _HRESULT_TYPEDEF_(0x80156202L)  // The specified source (client) is not permitted to execute this method
#define XONLINE_E_COMP_REGISTRATION_CLOSED              _HRESULT_TYPEDEF_(0x80156203L)  // The competition is closed to registration
#define XONLINE_E_COMP_FULL                             _HRESULT_TYPEDEF_(0x80156204L)  // The competition has reached it's max enrollment
#define XONLINE_E_COMP_NOT_REGISTERED                   _HRESULT_TYPEDEF_(0x80156205L)  // The user or team isn't registered for the competition
#define XONLINE_E_COMP_CANCELLED                        _HRESULT_TYPEDEF_(0x80156206L)  // The competition has been cancelled, and the operation is invalid.
#define XONLINE_E_COMP_CHECKIN_TIME_INVALID             _HRESULT_TYPEDEF_(0x80156207L)  // The user is attempting to checkin to an event outside the allowed time.
#define XONLINE_E_COMP_CHECKIN_BAD_EVENT                _HRESULT_TYPEDEF_(0x80156208L)  // The user is attempting to checkin to an event in which they are not a valid participant.
#define XONLINE_E_COMP_EVENT_SCORED                     _HRESULT_TYPEDEF_(0x80156209L)  // The user is attempting to checkin to an event which has already been scored by the service (user has forfeited or been ejected)
#define XONLINE_S_COMP_EVENT_SCORED                     _HRESULT_TYPEDEF_(0x00156209L)  // The user is attempting to checkin to an event but the users event has been updated. Re-query for a new event
#define XONLINE_E_COMP_UNEXPECTED                       _HRESULT_TYPEDEF_(0x80156210L)  // Results from the Database are unexpected or inconsistent with the current operation.
#define XONLINE_E_COMP_TOPOLOGY_ERROR                   _HRESULT_TYPEDEF_(0x80156216L)  // The topology request cannot be fulfilled by the server
#define XONLINE_E_COMP_TOPOLOGY_PENDING                 _HRESULT_TYPEDEF_(0x80156217L)  // The topology request has not completed yet
#define XONLINE_E_COMP_CHECKIN_TOO_EARLY                _HRESULT_TYPEDEF_(0x80156218L)  // The user is attempting to checkin to an event before the allowed time.
#define XONLINE_E_COMP_ALREADY_REGISTERED               _HRESULT_TYPEDEF_(0x80156219L)  // The user has already registered for this competition.
#define XONLINE_E_COMP_INVALID_ENTRANT_TYPE             _HRESULT_TYPEDEF_(0x8015621AL)  // dwTeamId was non-0 for a user competition, or dwTeamId was 0 for a team competition
#define XONLINE_E_COMP_TOO_LATE                         _HRESULT_TYPEDEF_(0x8015621BL)  // The time alloted for performing the requested action has already passed.
#define XONLINE_E_COMP_TOO_EARLY                        _HRESULT_TYPEDEF_(0x8015621CL)  // The specified action cannot yet be peformed .
#define XONLINE_E_COMP_NO_BYES_AVAILABLE                _HRESULT_TYPEDEF_(0x8015621DL)  // No byes remain to be granted
#define XONLINE_E_COMP_SERVICE_OUTAGE                   _HRESULT_TYPEDEF_(0x8015621EL)  // A service outage has occured, try again in a bit

// Errors returned by the v1 Message Service            = 0x801570XX
#define XONLINE_E_MSGSVR_INVALID_REQUEST                _HRESULT_TYPEDEF_(0x80157001L)  // an invalid request type was received

// Errors returned by the String Service                = 0x801571XX
#define XONLINE_E_STRING_TOO_LONG                       _HRESULT_TYPEDEF_(0x80157101L)  // the string was longer than the allowed maximum
#define XONLINE_E_STRING_OFFENSIVE_TEXT                 _HRESULT_TYPEDEF_(0x80157102L)  // the string contains offensive text
#define XONLINE_E_STRING_NO_DEFAULT_STRING              _HRESULT_TYPEDEF_(0x80157103L)  // returned by AddString when no string of the language specified as the default is found
#define XONLINE_E_STRING_INVALID_LANGUAGE               _HRESULT_TYPEDEF_(0x80157104L)  // returned by AddString when an invalid language is specified for a string
#define XONLINE_E_STRING_LANGUAGE_DUPLICATE             _HRESULT_TYPEDEF_(0x80157105L)  // returned by AddString when a language is specified more than once in a single request

// Errors returned by the Feedback Service              = 0x801580XX
#define XONLINE_E_FEEDBACK_NULL_TARGET                  _HRESULT_TYPEDEF_(0x80158001L) // target PUID of feedback is NULL
#define XONLINE_E_FEEDBACK_BAD_TYPE                     _HRESULT_TYPEDEF_(0x80158002L) // bad feedback type
#define XONLINE_E_FEEDBACK_CANNOT_LOG                   _HRESULT_TYPEDEF_(0x80158006L) // cannot write to feedback log

// Errors returned by the lists service                 = 0x801581XX
#define XONLINE_E_LISTS_ERROR                           _HRESULT_TYPEDEF_(0x80158100)   // non-specific (catch-all) component error
#define XONLINE_E_LISTS_PROPERTIES_TOO_LONG             _HRESULT_TYPEDEF_(0x80158101)   // list properties XML exceeds maximum length (1000)
#define XONLINE_E_LISTS_INVALID_XML                     _HRESULT_TYPEDEF_(0x80158102)   // XML failed schema validation
#define XONLINE_E_LISTS_MALFORMED_XML                   _HRESULT_TYPEDEF_(0x80158103)   // XML not well-formed
#define XONLINE_E_LISTS_ID_MUST_BE_WILDCARD             _HRESULT_TYPEDEF_(0x80158104)   // list ID must be wildcard when list type is wildcard
#define XONLINE_E_LISTS_ITEM_TOO_LONG                   _HRESULT_TYPEDEF_(0x80158105)   // list item XML exceeds maximum length
#define XONLINE_E_LISTS_DUPLICATE_IDS                   _HRESULT_TYPEDEF_(0x80158106)   // arguments contain duplicate item IDs
#define XONLINE_E_LISTS_EMPTY_PARAMETER                 _HRESULT_TYPEDEF_(0x80158107)   // null or empty parameter array
#define XONLINE_E_LISTS_NONEXISTENT_LIST_TYPE           _HRESULT_TYPEDEF_(0x80158108)   // nonexistent list type
#define XONLINE_E_LISTS_TOO_MANY_INSTANCES              _HRESULT_TYPEDEF_(0x80158109)   // new list would exceed maximum instances
#define XONLINE_E_LISTS_NAME_TOO_LONG                   _HRESULT_TYPEDEF_(0x8015810A)   // list name exceeds maximum length (100)
#define XONLINE_E_LISTS_NONEXISTENT_LIST                _HRESULT_TYPEDEF_(0x80158110)   // nonexistent list instance
#define XONLINE_E_LISTS_TOO_MANY_ITEMS                  _HRESULT_TYPEDEF_(0x80158111)   // new items would exceed maximum items
#define XONLINE_E_LISTS_DUPLICATE_ITEM                  _HRESULT_TYPEDEF_(0x80158112)   // item with given ID already exists in the list
#define XONLINE_E_LISTS_NONEXISTENT_ITEM                _HRESULT_TYPEDEF_(0x80158113)   // nonexistent list item
#define XONLINE_E_LISTS_DUPLICATE_INDEX                 _HRESULT_TYPEDEF_(0x80158114)   // duplicate index given
#define XONLINE_E_LISTS_INVALID_INDEX                   _HRESULT_TYPEDEF_(0x80158115)   // invalid index given
#define XONLINE_E_LISTS_DUPLICATE_LIST                  _HRESULT_TYPEDEF_(0x80158116)   // user already has list with given name
#define XONLINE_E_LISTS_INVALID_PAGE_SIZE               _HRESULT_TYPEDEF_(0x80158117)   // invalid page size (1 <= pageSize <= max results)
#define XONLINE_E_LISTS_INCONSISTENT_VIEW               _HRESULT_TYPEDEF_(0x80158118)   // timestamp argument does not match list timestamp
#define XONLINE_E_LISTS_INVALID_ORDER                   _HRESULT_TYPEDEF_(0x80158119)   // invalid order direction (1 ascending, 2 descending)
#define XONLINE_E_LISTS_API_MISMATCH                    _HRESULT_TYPEDEF_(0x80158120)   // lists of this type should use a different API set

#define XONLINE_E_LISTS_CREATE_LIST_ERROR               _HRESULT_TYPEDEF_(0x80158180)   // non-specific (catch-all) api error
#define XONLINE_E_LISTS_DELETE_ITEMS_ERROR              _HRESULT_TYPEDEF_(0x80158181)   // non-specific (catch-all) api error
#define XONLINE_E_LISTS_DELETE_LIST_ERROR               _HRESULT_TYPEDEF_(0x80158182)   // non-specific (catch-all) api error
#define XONLINE_E_LISTS_GRANT_ACCESS_ERROR              _HRESULT_TYPEDEF_(0x80158183)   // non-specific (catch-all) api error
#define XONLINE_E_LISTS_INSERT_ITEMS_ERROR              _HRESULT_TYPEDEF_(0x80158184)   // non-specific (catch-all) api error
#define XONLINE_E_LISTS_MODIFY_ITEMS_ERROR              _HRESULT_TYPEDEF_(0x80158185)   // non-specific (catch-all) api error
#define XONLINE_E_LISTS_MODIFY_LIST_ERROR               _HRESULT_TYPEDEF_(0x80158186)   // non-specific (catch-all) api error
#define XONLINE_E_LISTS_QUERY_ITEMS_ERROR               _HRESULT_TYPEDEF_(0x80158187)   // non-specific (catch-all) api error
#define XONLINE_E_LISTS_QUERY_LISTS_ERROR               _HRESULT_TYPEDEF_(0x80158188)   // non-specific (catch-all) api error
#define XONLINE_E_LISTS_REVOKE_ACCESS_ERROR             _HRESULT_TYPEDEF_(0x80158189)   // non-specific (catch-all) api error
#define XONLINE_E_LISTS_MOVE_ITEMS_ERROR                _HRESULT_TYPEDEF_(0x8015818A)   // non-specific (catch-all) api error

#define XONLINE_E_DOWNLOAD_QUEUE_CREATE_QUEUE_ERROR     _HRESULT_TYPEDEF_(0x801581C0)   // non-specific (catch-all) api error
#define XONLINE_E_DOWNLOAD_QUEUE_DELETE_ITEMS_ERROR     _HRESULT_TYPEDEF_(0x801581C1)   // non-specific (catch-all) api error
#define XONLINE_E_DOWNLOAD_QUEUE_DELETE_QUEUE_ERROR     _HRESULT_TYPEDEF_(0x801581C2)   // non-specific (catch-all) api error (not used)
#define XONLINE_E_DOWNLOAD_QUEUE_GRANT_ACCESS_ERROR     _HRESULT_TYPEDEF_(0x801581C3)   // non-specific (catch-all) api error
#define XONLINE_E_DOWNLOAD_QUEUE_INSERT_ITEMS_ERROR     _HRESULT_TYPEDEF_(0x801581C4)   // non-specific (catch-all) api error
#define XONLINE_E_DOWNLOAD_QUEUE_MODIFY_ITEMS_ERROR     _HRESULT_TYPEDEF_(0x801581C5)   // non-specific (catch-all) api error
#define XONLINE_E_DOWNLOAD_QUEUE_MODIFY_QUEUE_ERROR     _HRESULT_TYPEDEF_(0x801581C6)   // non-specific (catch-all) api error
#define XONLINE_E_DOWNLOAD_QUEUE_QUERY_ITEMS_ERROR      _HRESULT_TYPEDEF_(0x801581C7)   // non-specific (catch-all) api error
#define XONLINE_E_DOWNLOAD_QUEUE_QUERY_QUEUES_ERROR     _HRESULT_TYPEDEF_(0x801581C8)   // non-specific (catch-all) api error
#define XONLINE_E_DOWNLOAD_QUEUE_REVOKE_ACCESS_ERROR    _HRESULT_TYPEDEF_(0x801581C9)   // non-specific (catch-all) api error
#define XONLINE_E_DOWNLOAD_QUEUE_MOVE_ITEMS_ERROR       _HRESULT_TYPEDEF_(0x801581CA)   // non-specific (catch-all) api error

// Errors returned by the Statistics Service            = 0x80159XXX
#define XONLINE_E_STAT_BAD_REQUEST                      _HRESULT_TYPEDEF_(0x80159001L)   // server received incorrectly formatted request.
#define XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD     _HRESULT_TYPEDEF_(0x80159002L)   // title or leaderboard id were not recognized by the server.
#define XONLINE_E_STAT_TOO_MANY_SPECS                   _HRESULT_TYPEDEF_(0x80159004L)   // too many stat specs in a request.
#define XONLINE_E_STAT_TOO_MANY_STATS                   _HRESULT_TYPEDEF_(0x80159005L)   // too many stats in a spec or already stored for the user.
#define XONLINE_E_STAT_USER_NOT_FOUND                   _HRESULT_TYPEDEF_(0x80159003L)   // user not found.
#define XONLINE_E_STAT_SET_FAILED_0                     _HRESULT_TYPEDEF_(0x80159100L)   // set operation failed on spec index 0
#define XONLINE_E_STAT_PERMISSION_DENIED                _HRESULT_TYPEDEF_(0x80159200L)   // operation failed because of credentials. UserId is not logged in or this operation is not supported in production (e.g. userId=0 in XOnlineStatReset)
#define XONLINE_E_STAT_LEADERBOARD_WAS_RESET            _HRESULT_TYPEDEF_(0x80159201L)   // operation failed because user was logged on before the leaderboard was reset.
#define XONLINE_E_STAT_INVALID_ATTACHMENT               _HRESULT_TYPEDEF_(0x80159202L)   // attachment is invalid.
#define XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT            _HRESULT_TYPEDEF_(0x00159203L)   // Use XOnlineStatWriteGetResults to get a handle to upload a attachment.
#define XONLINE_E_STAT_TOO_MANY_PARAMETERS              _HRESULT_TYPEDEF_(0x80159204L)
#define XONLINE_E_STAT_TOO_MANY_PROCEDURES              _HRESULT_TYPEDEF_(0x80159205L)
#define XONLINE_E_STAT_STAT_POST_PROC_ERROR             _HRESULT_TYPEDEF_(0x80159206L)

//  Errors returned by xsuppapi service                 = 0x8015A0XX

// Errors returned by Signature Service                 = 0x8015B0XX
#define XONLINE_E_SIGNATURE_VER_INVALID_SIGNATURE       _HRESULT_TYPEDEF_(0x8015B001L)  // presented signature does not match
#define XONLINE_E_SIGNATURE_VER_UNKNOWN_KEY_VER         _HRESULT_TYPEDEF_(0x8015B002L)  // signature key version specified is not found among the valid signature keys
#define XONLINE_E_SIGNATURE_VER_UNKNOWN_SIGNATURE_VER   _HRESULT_TYPEDEF_(0x8015B003L)  // signature version is unknown, currently only version 1 is supported
#define XONLINE_E_SIGNATURE_BANNED_XBOX                 _HRESULT_TYPEDEF_(0x8015B004L)  // signature is not calculated or revoked because Xbox is banned
#define XONLINE_E_SIGNATURE_BANNED_USER                 _HRESULT_TYPEDEF_(0x8015B005L)  // signature is not calculated or revoked because at least one user is banned
#define XONLINE_E_SIGNATURE_BANNED_TITLE                _HRESULT_TYPEDEF_(0x8015B006L)  // signature is not calculated or revoked because the given title and version is banned
#define XONLINE_E_SIGNATURE_BANNED_DIGEST               _HRESULT_TYPEDEF_(0x8015B007L)  // signature is not calculated or revoked because the digest is banned
#define XONLINE_E_SIGNATURE_GET_BAD_AUTH_DATA           _HRESULT_TYPEDEF_(0x8015B008L)  // fail to retrieve AuthData from SG, returned by GetSigningKey api
#define XONLINE_E_SIGNATURE_SERVICE_UNAVAILABLE         _HRESULT_TYPEDEF_(0x8015B009L)  // fail to retrieve a signature server master key, returned by GetSigningKey or SignOnBehalf api

// Errors returned by Arbitration Service                          = 0x8015B1XX
#define XONLINE_E_ARBITRATION_SERVICE_UNAVAILABLE                  _HRESULT_TYPEDEF_(0x8015B101L)   // Service temporarily unavailable
#define XONLINE_E_ARBITRATION_INVALID_REQUEST                      _HRESULT_TYPEDEF_(0x8015B102L)   // The request is invalidly formatted
#define XONLINE_E_ARBITRATION_SESSION_NOT_FOUND                    _HRESULT_TYPEDEF_(0x8015B103L)   // The session is not found or has expired
#define XONLINE_E_ARBITRATION_REGISTRATION_FLAGS_MISMATCH          _HRESULT_TYPEDEF_(0x8015B104L)   // The session was registered with different flags by another Xbox
#define XONLINE_E_ARBITRATION_REGISTRATION_SESSION_TIME_MISMATCH   _HRESULT_TYPEDEF_(0x8015B105L)   // The session was registered with a different session time by another Xbox
#define XONLINE_E_ARBITRATION_REGISTRATION_TOO_LATE                _HRESULT_TYPEDEF_(0x8015B106L)   // Registration came too late, the session has already been arbitrated
#define XONLINE_E_ARBITRATION_NEED_TO_REGISTER_FIRST               _HRESULT_TYPEDEF_(0x8015B107L)   // Must register in seesion first, before any other activity
#define XONLINE_E_ARBITRATION_TIME_EXTENSION_NOT_ALLOWED           _HRESULT_TYPEDEF_(0x8015B108L)   // Time extension of this session not allowed, or session is already arbitrated
#define XONLINE_E_ARBITRATION_INCONSISTENT_FLAGS                   _HRESULT_TYPEDEF_(0x8015B109L)   // Inconsistent flags are used in the request
#define XONLINE_E_ARBITRATION_INCONSISTENT_COMPETITION_STATUS      _HRESULT_TYPEDEF_(0x8015B10AL)   // Whether the session is a competition is inconsistent between registration and report
#define XONLINE_E_ARBITRATION_REPORT_ALREADY_CALLED                _HRESULT_TYPEDEF_(0x8015b10BL)   // Report call for this session already made by this client
#define XONLINE_E_ARBITRATION_TOO_MANY_XBOXES_IN_SESSION           _HRESULT_TYPEDEF_(0x8015b10CL)   // Only up to 255 Xboxes can register in a session
#define XONLINE_E_ARBITRATION_1_XBOX_1_USER_SESSION_NOT_ALLOWED    _HRESULT_TYPEDEF_(0x8015b10DL)   // Single Xbox single user sessions should not be arbitrated
#define XONLINE_E_ARBITRATION_REPORT_TOO_LARGE                     _HRESULT_TYPEDEF_(0x8015b10EL)   // The stats or query submission is too large
#define XONLINE_E_ARBITRATION_INVALID_TEAMTICKET                   _HRESULT_TYPEDEF_(0x8015b10FL)   // An invalid team ticket was submitted
// Arbitration success HRESULTS
#define XONLINE_S_ARBITRATION_INVALID_XBOX_SPECIFIED               _HRESULT_TYPEDEF_(0x0015b1F0L)   // Invalid/duplicate Xbox specified in lost connectivity or suspicious info. Never the less, this report is accepted
#define XONLINE_S_ARBITRATION_INVALID_USER_SPECIFIED               _HRESULT_TYPEDEF_(0x0015b1F1L)   // Invalid/duplicate user specified in lost connectivity or suspicious info. Never the less, this report is accepted
#define XONLINE_S_ARBITRATION_DIFFERENT_RESULTS_DETECTED           _HRESULT_TYPEDEF_(0x0015b1F2L)   // Differing result submissions have been detected in this session. Never the less, this report submission is accepted

// Errors returned by the Storage services              = 0x8015C0XX
#define XONLINE_E_STORAGE_INVALID_REQUEST               _HRESULT_TYPEDEF_(0x8015c001L)  // Request is invalid
#define XONLINE_E_STORAGE_ACCESS_DENIED                 _HRESULT_TYPEDEF_(0x8015c002L)  // Client doesn't have the rights to upload the file
#define XONLINE_E_STORAGE_FILE_IS_TOO_BIG               _HRESULT_TYPEDEF_(0x8015c003L)  // File is too big
#define XONLINE_E_STORAGE_FILE_NOT_FOUND                _HRESULT_TYPEDEF_(0x8015c004L)  // File not found
#define XONLINE_E_STORAGE_INVALID_ACCESS_TOKEN          _HRESULT_TYPEDEF_(0x8015c005L)  // Access token signature is invalid
#define XONLINE_E_STORAGE_CANNOT_FIND_PATH              _HRESULT_TYPEDEF_(0x8015c006L)  // name resolution failed
#define XONLINE_E_STORAGE_FILE_IS_ELSEWHERE             _HRESULT_TYPEDEF_(0x8015c007L)  // redirection request
#define XONLINE_E_STORAGE_INVALID_STORAGE_PATH          _HRESULT_TYPEDEF_(0x8015c008L)  // Invalid storage path
#define XONLINE_E_STORAGE_INVALID_FACILITY              _HRESULT_TYPEDEF_(0x8015c009L)  // Invalid facility code
#define XONLINE_E_STORAGE_UNKNOWN_DOMAIN                _HRESULT_TYPEDEF_(0x8015c00AL)  // Bad pathname
#define XONLINE_E_STORAGE_SYNC_TIME_SKEW                _HRESULT_TYPEDEF_(0x8015c00BL)  // SyncDomain timestamp skew
#define XONLINE_E_STORAGE_SYNC_TIME_SKEW_LOCALTIME      _HRESULT_TYPEDEF_(0x8015c00CL)  // SyncDomain timestamp appears to be localtime
#define XONLINE_E_STORAGE_QUOTA_EXCEEDED                _HRESULT_TYPEDEF_(0x8015c00DL)  // Quota exceeded for storage domain
#define XONLINE_E_STORAGE_UNSUPPORTED_CONTENT_TYPE      _HRESULT_TYPEDEF_(0x8015c00EL)  // The type of the content is not supported by this API

#define XONLINE_S_STORAGE_FILE_NOT_MODIFIED             _HRESULT_TYPEDEF_(0x0015c013L)  // The file was not modified since the last installation

// Errors returned by the LIVEINFO Service              = 0x8015C1XX
#define XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG          _HRESULT_TYPEDEF_(0x8015c101L)  // Config name is invalid
#define XONLINE_E_LIVEINFO_HIVE_ERROR_LOADING_CONFIG    _HRESULT_TYPEDEF_(0x8015C102L)  // Error occured loading config

// Errors used by the KDC internally
#define XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY         _HRESULT_TYPEDEF_(0x8015C301L)  // A backend resource was too busy to service the request

// Errors returned by billing services                      = 0x80162XXX - 0x8016EXXX
#define XONLINE_E_BILLING_AUTHORIZATION_FAILED              _HRESULT_TYPEDEF_(0x80167611) // Credit card authorization failed; user should update credit card info in Dash.
#define XONLINE_E_BILLING_CREDIT_CARD_EXPIRED               _HRESULT_TYPEDEF_(0x80167531) // The credit card has expired or will expire this month; user should update card info in Dash.
#define XONLINE_E_BILLING_NON_ACTIVE_ACCOUNT                _HRESULT_TYPEDEF_(0x80169d94) // The account specified is no longer active; user should call customer service
#define XONLINE_E_BILLING_INVALID_PAYMENT_INSTRUMENT_STATUS _HRESULT_TYPEDEF_(0x80169e7f) // User's payment instrument is in a bad state. They should call customer service to rectify the issue.


//@@BEGIN_MSINTERNAL
// ====================================================================
// Localization defines

#define XOnlineIsOnlineError(hr) (((hr) & 0xFFFF0000L) == 0x80150000L)


//@@END_MSINTERNAL



//@@BEGIN_MSINTERNAL

// ====================================================================
// SGADDR

#pragma pack(push, 1)

typedef struct _SGADDR {
    IN_ADDR         inaSg;              // IP address of the SG for the client
    DWORD           dwSpiSg;            // Pseudo-random identifier assigned by the SG
    ULONGLONG       qwXboxID;           // Unique identifier of client machine account
    BYTE            abReserved[4];      // Reserved (must be zero)
} SGADDR;

typedef struct _SGADDR2 {
    IN_ADDR         inaSg;
    DWORD           dwSpiSg;            // Pseudo-random identifier assigned by the SG
    ULONGLONG       qwXboxID;           // Unique identifier of client machine account
    BYTE            bPlatform;          // Platform type XPLT_*
    BYTE            abReserved[3];      // Reserved (must be zero)
} SGADDR2;

#pragma pack(pop)

//@@END_MSINTERNAL


//@@BEGIN_MSINTERNAL

// ====================================================================
// XBOX_LIBRARY_VERSION

#pragma pack(push, 1)

typedef struct _XBOX_LIBRARY_VERSION
{
    WORD wMajorVersion;
    WORD wMinorVersion;
    WORD wBuildNumber;
    WORD wQFENumber;
} XBOX_LIBRARY_VERSION;

// How to convert an XBOX_LIBRARY_VERSION (aka ClientVersion) to a DWORD, from
// XamUpdateGetCurrentSystemVersion in \private\xam\xam\update.cpp in client tree.
//
// dwVersion |= ((DWORD) (XboxKrnlVersion->Major & 0xF)) << 28;
// dwVersion |= ((DWORD) (XboxKrnlVersion->Minor & 0xF)) << 24;
// dwVersion |= ((DWORD) (XboxKrnlVersion->Build & 0xFFFF)) << 8;
// dwVersion |= XboxKrnlVersion->Qfe & 0xFF;
//
// DWORD dwVersion bits:  MMMMmmmm BBBBBBBB BBBBBBBB QQQQQQQQ

#define CLIENTVERSION_TO_DWORD(xlVer) \
    ((xlVer).wMajorVersion & 0xF)    << 28 | \
    ((xlVer).wMinorVersion & 0xF)    << 24 | \
    ((xlVer).wBuildNumber  & 0xFFFF) << 8  | \
    ((xlVer).wQFENumber    & 0xFF)

#define DWORD_TO_CLIENTVERSION(dwVer) { \
    (WORD)(dwVer >> 28) & 0xF, \
    (WORD)(dwVer >> 24) & 0xF, \
    (WORD)(dwVer >>  8) & 0xFFFF, \
    (WORD)(dwVer      ) & 0xFF }

#pragma pack(pop)

//@@END_MSINTERNAL

//@@BEGIN_MSINTERNAL
//@@END_MSINTERNAL


//
// XOnline Authentication
//

#define XONLINE_GAMERTAG_SIZE                   16
#define XONLINE_MAX_GAMERTAG_LENGTH             (XONLINE_GAMERTAG_SIZE - 1)
#define XONLINE_PASSCODE_LENGTH                  4
#define XONLINE_MAX_LOGON_USERS                  4
#define XONLINE_PC_SPONSOR_TOKEN_MAX_LENGTH      40
#define XONLINE_PC_ID_LENGTH                     8
#define XONLINE_PRESENCE_LOCALE_SIZE             40
#define XONLINE_MAX_CONSOLE_SERIAL_NUMBER_LENGTH 12

typedef enum {
    XONLINE_PASSCODE_DPAD_UP = 1,
    XONLINE_PASSCODE_DPAD_DOWN,
    XONLINE_PASSCODE_DPAD_LEFT,
    XONLINE_PASSCODE_DPAD_RIGHT,
    XONLINE_PASSCODE_GAMEPAD_X,
    XONLINE_PASSCODE_GAMEPAD_Y,
    XONLINE_PASSCODE_GAMEPAD_LEFT_TRIGGER = 9,
    XONLINE_PASSCODE_GAMEPAD_RIGHT_TRIGGER
} XONLINE_PASSCODE_TYPE;

typedef enum {
    XONLINE_NAT_OPEN = 1,
    XONLINE_NAT_MODERATE,
    XONLINE_NAT_STRICT
} XONLINE_NAT_TYPE;

//@@BEGIN_MSINTERNAL
//
// Services that can be passed to XOnlineLogon
//
//@@END_MSINTERNAL


#define XONLINE_PRESENCE_SERVICE                ((DWORD)1)
#define XONLINE_STRING_SERVICE                  ((DWORD)2)
#define XONLINE_AUTO_UPDATE_SERVICE             ((DWORD)3)
#define XONLINE_BASE_SUBSCRIPTION_SERVICE       ((DWORD)4)
#define XONLINE_USER_ACCOUNT_SERVICE            ((DWORD)5)
#define XONLINE_MATCHMAKING_SERVICE             ((DWORD)6)
#define XONLINE_STATISTICS_SERVICE              ((DWORD)7)
#define XONLINE_FEEDBACK_SERVICE                ((DWORD)8)
#define XONLINE_BILLING_OFFERING_SERVICE        ((DWORD)9)
#define XONLINE_NICKNAME_VERIFICATION_SERVICE   ((DWORD)9)
#define XONLINE_LISTS_SERVICE                   ((DWORD)10)
#define XONLINE_TOU_SERVICE                     ((DWORD)11)
#define XONLINE_SIGNATURE_SERVICE               ((DWORD)12)
#define XONLINE_QUERY_SERVICE                   ((DWORD)13)
#define XONLINE_NAME_RESOLUTION_SERVICE         ((DWORD)14)
#define XONLINE_STORAGE_SERVICE                 ((DWORD)15)
#define XONLINE_ARBITRATION_SERVICE             ((DWORD)16)
//@@BEGIN_MSINTERNAL
// Following service id is internal because it is referenced
// in the net stack but we are not exposing this service
#define XONLINE_USAGE_DATA_SERVICE              ((DWORD)17)
//@@END_MSINTERNAL
#define XONLINE_MESSAGING_SERVICE               ((DWORD)18)
#define XONLINE_TEAM_SERVICE                    ((DWORD)19)
#define XONLINE_NAT_TYPE_DETECTION_SERVICE      ((DWORD)20)
#define XONLINE_DRM_SERVICE                     ((DWORD)21)
#define XONLINE_MASSIVE_SERVICE                 ((DWORD)22)
#define XONLINE_PC_LOCATOR_SERVICE              ((DWORD)23)
//@@BEGIN_MSINTERNAL
#define XONLINE_XCRYPTO_SERVICE                 ((DWORD)24)
//@@END_MSINTERNAL
#define XONLINE_LIVEINFO_SERVICE                ((DWORD)25)
#define XONLINE_CONNECTION_SERVICE              ((DWORD)26)
#define XONLINE_RATINGS_SERVICE                 ((DWORD)27)
#define XONLINE_TESTFD_SERVICE                  ((DWORD)28)
#define XONLINE_STS_SERVICE                     ((DWORD)29)
#define XONLINE_REFLECTOR_SERVICE               ((DWORD)30)
#define XONLINE_SOCIAL_QUERY_SERVICE            ((DWORD)31)
#define XONLINE_VORTEX_SERVICE                  ((DWORD)32)
#define XONLINE_XSTS_SERVICE                    ((DWORD)33)
#define XONLINE_PROFILE_SERVICE                 ((DWORD)34)
#define XONLINE_PROGRESS_SERVICE                ((DWORD)35)

#define XONLINE_MAX_SERVICE                     ((DWORD)35)
#define XONLINE_INVALID_SERVICE                 ((DWORD)0)

//@@BEGIN_MSINTERNAL
//
// Used in dwUserFlags in XUID
//
//@@END_MSINTERNAL

#define XONLINE_USER_GUEST_MASK                 0x00000003
#define XONLINE_USER_NOSHOW_RATING_MASK         0x0000001C
#define XONLINE_USER_DISCONNECT_RATING_MASK     0x000000E0
#define XONLINE_USER_COUNTRY_MASK               0x0000ff00
#define XONLINE_USER_VOICE_NOT_ALLOWED          0x00010000
#define XONLINE_USER_PURCHASE_NOT_ALLOWED       0x00020000
#define XONLINE_USER_NICKNAME_NOT_ALLOWED       0x00040000
#define XONLINE_USER_SHARED_CONTENT_NOT_ALLOWED 0x00080000
#define XONLINE_USER_PARENTAL_CONTROLLED        0x01000000
#define XONLINE_USER_LANGUAGE_MASK              0x3E000000
#define XONLINE_USER_BILLING_NOTIFICATION       0x40000000

#define XONLINE_USER_TIER_BITS                  4
#define XONLINE_USER_TIER_OFFSET                20
#define XONLINE_USER_TIER_MAXIMUM               ((1 << XONLINE_USER_TIER_BITS) - 1)
#define XONLINE_USER_TIER_MASK                  (XONLINE_USER_TIER_MAXIMUM << XONLINE_USER_TIER_OFFSET)

#define XOnlineUserCountryId(dwUserFlags) ((BYTE)(((dwUserFlags) & XONLINE_USER_COUNTRY_MASK) >> 8))

#define XOnlineIsUserVoiceAllowed(dwUserFlags) (((dwUserFlags) & XONLINE_USER_VOICE_NOT_ALLOWED) == 0)

#define XOnlineIsUserPurchaseAllowed(dwUserFlags) (((dwUserFlags) & XONLINE_USER_PURCHASE_NOT_ALLOWED) == 0)

#define XOnlineIsUserNicknameAllowed(dwUserFlags) (((dwUserFlags) & XONLINE_USER_NICKNAME_NOT_ALLOWED) == 0)

#define XOnlineIsUserSharedContentAllowed(dwUserFlags) (((dwUserFlags) & XONLINE_USER_SHARED_CONTENT_NOT_ALLOWED) == 0)

#define XOnlineUserNoShowRating(dwUserFlags) (((dwUserFlags) & XONLINE_USER_NOSHOW_RATING_MASK) >> 2)

#define XOnlineUserDisconnectRating(dwUserFlags) (((dwUserFlags) & XONLINE_USER_DISCONNECT_RATING_MASK) >> 5)

#define XOnlineIsUserGuest(dwUserFlags) (((dwUserFlags) & XONLINE_USER_GUEST_MASK) != 0)

#define XOnlineUserGuestNumber(dwUserFlags) ((dwUserFlags) & XONLINE_USER_GUEST_MASK)

#define XOnlineSetUserGuestNumber(dwUserFlags,guestNumber) ((dwUserFlags) = ((dwUserFlags) & ~XONLINE_USER_GUEST_MASK) | (guestNumber & XONLINE_USER_GUEST_MASK))

#define XOnlineUserLanguageId(dwUserFlags) ((BYTE)(((dwUserFlags) & XONLINE_USER_LANGUAGE_MASK) >> 25))

#define XOnlineIsUserBillingNotification(dwUserFlags) (((dwUserFlags) & XONLINE_USER_BILLING_NOTIFICATION) != 0)

#pragma pack(push, 4)

typedef struct _XUID {
    union
    {
        ULONGLONG qwUserID;
        ULONGLONG qwTeamID;
    };
    DWORD dwUserFlags;
} XUID;

#pragma pack(pop)

#define XOnlineAreUsersIdentical(pXUID1, pXUID2) (((pXUID1)->qwUserID == (pXUID2)->qwUserID) && \
                (XOnlineUserGuestNumber((pXUID1)->dwUserFlags) == XOnlineUserGuestNumber((pXUID2)->dwUserFlags)))

#define XOnlineXUIDIsTeam(pxuid) (((pxuid)->qwUserID & 0xFF00000000000000) == 0xFE00000000000000)


//@@BEGIN_MSINTERNAL
//
//  Type of a offering ID
//
//@@END_MSINTERNAL
typedef ULONGLONG XOFFERING_ID;

//@@BEGIN_MSINTERNAL
//@@END_MSINTERNAL

//
// Offering enumeration APIs
//




//@@BEGIN_MSINTERNAL
//
// Country Codes
//
//@@END_MSINTERNAL
#define XONLINE_COUNTRY_UNITED_ARAB_EMIRATES 1
#define XONLINE_COUNTRY_ALBANIA              2
#define XONLINE_COUNTRY_ARMENIA              3
#define XONLINE_COUNTRY_ARGENTINA            4
#define XONLINE_COUNTRY_AUSTRIA              5
#define XONLINE_COUNTRY_AUSTRALIA            6
#define XONLINE_COUNTRY_AZERBAIJAN           7
#define XONLINE_COUNTRY_BELGIUM              8
#define XONLINE_COUNTRY_BULGARIA             9
#define XONLINE_COUNTRY_BAHRAIN              10
#define XONLINE_COUNTRY_BRUNEI_DARUSSALAM    11
#define XONLINE_COUNTRY_BOLIVIA              12
#define XONLINE_COUNTRY_BRAZIL               13
#define XONLINE_COUNTRY_BELARUS              14
#define XONLINE_COUNTRY_BELIZE               15
#define XONLINE_COUNTRY_CANADA               16
#define XONLINE_COUNTRY_SWITZERLAND          18
#define XONLINE_COUNTRY_CHILE                19
#define XONLINE_COUNTRY_CHINA                20
#define XONLINE_COUNTRY_COLOMBIA             21
#define XONLINE_COUNTRY_COSTA_RICA           22
#define XONLINE_COUNTRY_CZECH_REPUBLIC       23
#define XONLINE_COUNTRY_GERMANY              24
#define XONLINE_COUNTRY_DENMARK              25
#define XONLINE_COUNTRY_DOMINICAN_REPUBLIC   26
#define XONLINE_COUNTRY_ALGERIA              27
#define XONLINE_COUNTRY_ECUADOR              28
#define XONLINE_COUNTRY_ESTONIA              29
#define XONLINE_COUNTRY_EGYPT                30
#define XONLINE_COUNTRY_SPAIN                31
#define XONLINE_COUNTRY_FINLAND              32
#define XONLINE_COUNTRY_FAROE_ISLANDS        33
#define XONLINE_COUNTRY_FRANCE               34
#define XONLINE_COUNTRY_GREAT_BRITAIN        35
#define XONLINE_COUNTRY_GEORGIA              36
#define XONLINE_COUNTRY_GREECE               37
#define XONLINE_COUNTRY_GUATEMALA            38
#define XONLINE_COUNTRY_HONG_KONG            39
#define XONLINE_COUNTRY_HONDURAS             40
#define XONLINE_COUNTRY_CROATIA              41
#define XONLINE_COUNTRY_HUNGARY              42
#define XONLINE_COUNTRY_INDONESIA            43
#define XONLINE_COUNTRY_IRELAND              44
#define XONLINE_COUNTRY_ISRAEL               45
#define XONLINE_COUNTRY_INDIA                46
#define XONLINE_COUNTRY_IRAQ                 47
#define XONLINE_COUNTRY_IRAN                 48
#define XONLINE_COUNTRY_ICELAND              49
#define XONLINE_COUNTRY_ITALY                50
#define XONLINE_COUNTRY_JAMAICA              51
#define XONLINE_COUNTRY_JORDAN               52
#define XONLINE_COUNTRY_JAPAN                53
#define XONLINE_COUNTRY_KENYA                54
#define XONLINE_COUNTRY_KYRGYZSTAN           55
#define XONLINE_COUNTRY_KOREA                56
#define XONLINE_COUNTRY_KUWAIT               57
#define XONLINE_COUNTRY_KAZAKHSTAN           58
#define XONLINE_COUNTRY_LEBANON              59
#define XONLINE_COUNTRY_LIECHTENSTEIN        60
#define XONLINE_COUNTRY_LITHUANIA            61
#define XONLINE_COUNTRY_LUXEMBOURG           62
#define XONLINE_COUNTRY_LATVIA               63
#define XONLINE_COUNTRY_LIBYA                64
#define XONLINE_COUNTRY_MOROCCO              65
#define XONLINE_COUNTRY_MONACO               66
#define XONLINE_COUNTRY_MACEDONIA            67
#define XONLINE_COUNTRY_MONGOLIA             68
#define XONLINE_COUNTRY_MACAU                69
#define XONLINE_COUNTRY_MALDIVES             70
#define XONLINE_COUNTRY_MEXICO               71
#define XONLINE_COUNTRY_MALAYSIA             72
#define XONLINE_COUNTRY_NICARAGUA            73
#define XONLINE_COUNTRY_NETHERLANDS          74
#define XONLINE_COUNTRY_NORWAY               75
#define XONLINE_COUNTRY_NEW_ZEALAND          76
#define XONLINE_COUNTRY_OMAN                 77
#define XONLINE_COUNTRY_PANAMA               78
#define XONLINE_COUNTRY_PERU                 79
#define XONLINE_COUNTRY_PHILIPPINES          80
#define XONLINE_COUNTRY_PAKISTAN             81
#define XONLINE_COUNTRY_POLAND               82
#define XONLINE_COUNTRY_PUERTO_RICO          83
#define XONLINE_COUNTRY_PORTUGAL             84
#define XONLINE_COUNTRY_PARAGUAY             85
#define XONLINE_COUNTRY_QATAR                86
#define XONLINE_COUNTRY_ROMANIA              87
#define XONLINE_COUNTRY_RUSSIAN_FEDERATION   88
#define XONLINE_COUNTRY_SAUDI_ARABIA         89
#define XONLINE_COUNTRY_SWEDEN               90
#define XONLINE_COUNTRY_SINGAPORE            91
#define XONLINE_COUNTRY_SLOVENIA             92
#define XONLINE_COUNTRY_SLOVAK_REPUBLIC      93
#define XONLINE_COUNTRY_EL_SALVADOR          95
#define XONLINE_COUNTRY_SYRIA                96
#define XONLINE_COUNTRY_THAILAND             97
#define XONLINE_COUNTRY_TUNISIA              98
#define XONLINE_COUNTRY_TURKEY               99
#define XONLINE_COUNTRY_TRINIDAD_AND_TOBAGO  100
#define XONLINE_COUNTRY_TAIWAN               101
#define XONLINE_COUNTRY_UKRAINE              102
#define XONLINE_COUNTRY_UNITED_STATES        103
#define XONLINE_COUNTRY_URUGUAY              104
#define XONLINE_COUNTRY_UZBEKISTAN           105
#define XONLINE_COUNTRY_VENEZUELA            106
#define XONLINE_COUNTRY_VIET_NAM             107
#define XONLINE_COUNTRY_YEMEN                108
#define XONLINE_COUNTRY_SOUTH_AFRICA         109
#define XONLINE_COUNTRY_ZIMBABWE             110




//@@BEGIN_MSINTERNAL
//
// Offering Type bitflags
// This is a bitmask, so the next thing we define should be 0x4, not 0x3.
//
//@@END_MSINTERNAL

#define    XONLINE_OFFERING_SUBSCRIPTION        0x1
#define    XONLINE_OFFERING_CONTENT             0x2
//@@BEGIN_MSINTERNAL
#define    XONLINE_OFFERING_RENEWAL             0x4
//@@END_MSINTERNAL



//@@BEGIN_MSINTERNAL
//
// Common enumerate bit filters
//
//@@END_MSINTERNAL

#define XONLINE_OFFERING_BITFILTER_ALL          0xffffffff
#define XONLINE_OFFERING_TYPE_ALL               0xffffffff


//@@BEGIN_MSINTERNAL
//
// OfferingFlags bitflags
//
//@@END_MSINTERNAL

#define    XONLINE_OFFERING_IS_NOT_FREE         0x1
//@@BEGIN_MSINTERNAL
#define    XONLINE_OFFERING_REQUIRES_SUB_CODE   0x2
//@@END_MSINTERNAL

//@@BEGIN_MSINTERNAL
//
//  Macro to determine whether an offering back from enumeration is free.
//  This is to be passed the fOfferingFlags field of an XONLINEOFFERING_INFO.
//
//@@END_MSINTERNAL

#define XOnlineOfferingIsFree(x)    (((x) & XONLINE_OFFERING_IS_NOT_FREE) == 0)

//@@BEGIN_MSINTERNAL
//
// Offering enumeration parameters struct
//
//@@END_MSINTERNAL

#pragma pack(push, 1)
typedef struct _XONLINEOFFERING_ENUM_PARAMS
{
    DWORD       dwOfferingType;    // Filter on offering type
    DWORD       dwBitFilter;       // Bitfield for filtering offerings
    DWORD       dwDescriptionIndex;// Publisher-specific index
    WORD        wStartingIndex;    // Starting index to enumerate
    WORD        wMaxResults;       // Desired max number of results
} XONLINEOFFERING_ENUM_PARAMS, *PXONLINEOFFERING_ENUM_PARAMS;
#pragma pack(pop)

//@@BEGIN_MSINTERNAL
//
// Offering enumeration record
// XONLINEOFFERING_ENUM_MAX_TITLE_DATA_SIZE should be equal to
// MAX_BINTEXT_SIZE in private\sdktools\content\common\metadata.c
//
//@@END_MSINTERNAL

#pragma pack(push, 1)
typedef struct _XONLINEOFFERING_INFO{
    XOFFERING_ID        OfferingId;             // Offering ID
    DWORD               dwOfferingType;         // Offering type
    DWORD               dwBitFlags;             // Package-specific flags
    DWORD               dwPackageSize;          // Package wire size (bytes)
    DWORD               dwInstallSize;          // Installed size (blocks)
    FILETIME            ftActivationDate;       // Activation date of package
    DWORD               dwRating;               // Package rating
    WORD                fOfferingFlags;         // Per-offering flags
    DWORD               dwTitleSpecificData;    // Size of data blob (bytes)
    PBYTE               pbTitleSpecificData;    // Pointer to data blob
} XONLINEOFFERING_INFO, *PXONLINEOFFERING_INFO;
#pragma pack(pop)

#define XONLINEOFFERING_ENUM_MAX_TITLE_DATA_SIZE    (8000)

//@@BEGIN_MSINTERNAL
//@@END_MSINTERNAL

//
// Messaging
//

#define XONLINE_MAX_NUM_MESSAGES        125
#define XONLINE_MAX_MESSAGE_RECIPIENTS  100
#define XONLINE_MAX_MESSAGE_DETAILS     4096

//@@BEGIN_MSINTERNAL
//@@END_MSINTERNAL

//
// Message Flags
//
#define XONLINE_MSG_FLAG_REQUIRED               0x00000001 // The user is required to read this message
#define XONLINE_MSG_FLAG_RECOMMENDED            0x00000002 // The user has a system recommended message
#define XONLINE_MSG_FLAG_HAS_VOICE              0x00000004 // This message contains a voice attachment
#define XONLINE_MSG_FLAG_HAS_TEXT               0x00000008 // This message contains a text body
#define XONLINE_MSG_FLAG_READ                   0x00000010 // This message has been read
#define XONLINE_MSG_FLAG_NON_EXPORTABLE         0x00000020 // This message should only be displayed on Xbox consoles, not the web
#define XONLINE_MSG_FLAG_TEAM_CONTEXT           0x00000040 // This message's sender context refers to a team ID
#define XONLINE_MSG_FLAG_COMP_CONTEXT           0x00000080 // This message's sender context refers to a competition event or entity ID
#define XONLINE_MSG_FLAG_ALTERNATE_TITLE        0x00000100 // This message is from an alternate Title of the currently logged on title (only available on Xbox consoles)
#define XONLINE_MSG_FLAG_MARKETING              0x00000200 // Used on title-sent messages to indicate the message is marketing-related and opt-in settings should be checked
#define XONLINE_MSG_FLAG_MS_MARKETING           0x00000400 // Used on title-sent messages to indicate the message is a Microsoft marketing-related and MS opt-in settings should be checked
#define XONLINE_MSG_FLAG_HAS_PHOTO              0x00000800 // This message has a photo attachment
#define XONLINE_MSG_FLAG_XENON_COMPATIBLE       0x00001000 // This message is xenon only
#define XONLINE_MSG_FLAGS_TITLE_RESERVED        0xFF000000 // Flags reserved for title custom messages
//@@BEGIN_MSINTERNAL
#define XONLINE_MSG_FLAG_SENDER_IS_FRIEND       0x00800000 // Used by Notification to detect invites that should go to V1 clients, also used by clients to allow cross-title invites
#define XONLINE_MSG_FLAG_RECV_DETAILS_NEEDED    0x00200000 // Used by the client on received summaries to indicate that the title has requested downloading details
#define XONLINE_MSG_FLAG_SEND_MSG_OWNED         0x00200000 // Used by the client on message sends to indicate that the message handle is owned by the Send operation
#define XONLINE_MSG_FLAGS_RESERVED              0x005FF000 // Flags reserved for future use
#define XONLINE_MSG_FLAGS_VALID_SEND_MASK       ( XONLINE_MSG_FLAGS_TITLE_RESERVED | \
                                                  XONLINE_MSG_FLAG_NON_EXPORTABLE | \
                                                  XONLINE_MSG_FLAG_REQUIRED | \
                                                  XONLINE_MSG_FLAG_RECOMMENDED | \
                                                  XONLINE_MSG_FLAG_HAS_VOICE | \
                                                  XONLINE_MSG_FLAG_HAS_TEXT | \
                                                  XONLINE_MSG_FLAG_TEAM_CONTEXT | \
                                                  XONLINE_MSG_FLAG_COMP_CONTEXT | \
                                                  XONLINE_MSG_FLAG_MARKETING | \
                                                  XONLINE_MSG_FLAG_MS_MARKETING | \
                                                  XONLINE_MSG_FLAG_HAS_PHOTO | \
                                                  XONLINE_MSG_FLAG_XENON_COMPATIBLE) // Flags valid in a call to send a message
#define XONLINE_MSG_FLAGS_TITLE_SETABLE         ( XONLINE_MSG_FLAG_READ | \
                                                  XONLINE_MSG_FLAGS_TITLE_RESERVED ) // Flags a title is allowed to set on an already sent message
#define XONLINE_MSG_FLAGS_TITLE_CLEARABLE       ( XONLINE_MSG_FLAGS_TITLE_RESERVED ) // Flags a title is allowed to clear on an already sent message
//@@END_MSINTERNAL

//
// Message Property Types
//
#define XONLINE_MSG_PROP_TYPE_NULL         ((BYTE)  1) // The property contains no data
#define XONLINE_MSG_PROP_TYPE_I1           ((BYTE)  2) // The property value points to 8-bits of data
#define XONLINE_MSG_PROP_TYPE_I2           ((BYTE)  3) // The property value points to 16-bits of data
#define XONLINE_MSG_PROP_TYPE_I4           ((BYTE)  4) // The property value points to 32-bits of data
#define XONLINE_MSG_PROP_TYPE_I8           ((BYTE)  5) // The property value points to 64-bits of data
#define XONLINE_MSG_PROP_TYPE_STRING       ((BYTE)  6) // The property value points to a NULL-terminated wide character string
#define XONLINE_MSG_PROP_TYPE_FILETIME     ((BYTE)  7) // The property value points to a time value
#define XONLINE_MSG_PROP_TYPE_BINARY       ((BYTE)  8) // The property value points to a binary blob that fits in the message details
#define XONLINE_MSG_PROP_TYPE_ATTACHMENT   ((BYTE)  9) // The property value points to a binary blob (or directory path, depending on attachment flags) that will be uploaded to storage during XOnlineMessageSend
#define XONLINE_MSG_PROP_TYPE_BOOL         ((BYTE) 10) // The property value points to a boolean value (1=TRUE, 0=FALSE)
#define XONLINE_MSG_PROP_TYPE_STRING_ID    ((BYTE) 11) // The property value contains a string ID whose text can be requested from the string service

//
// Attachment Flags
//
#define XONLINE_MSG_ATTACHMENT_FLAG_NON_EXPORTABLE  0x00000001 // This attachment should not be visible when the message is displayed on the web
#define XONLINE_MSG_ATTACHMENT_FLAG_DIRECTORY       0x00000002 // The property value points to an ANSI path string to a local directory that will be uploaded to storage, instead of a binary blob
//@@BEGIN_MSINTERNAL
#define XONLINE_MSG_ATTACHMENT_FLAGS_RESERVED       0xFFFFFFFC // Flags reserved for future use
//@@END_MSINTERNAL


//
// Message Property Tags
// Property tags occupy a word where the upper byte indicates the property's data type, and
// the lower byte indicates a unique identifier for the property.  Property identifiers only
// need to be unique within a given message type.
//
#define XONLINE_MSG_PROP_TAG(type, id)      ((BYTE)(type) << 8 | (BYTE)(id))
#define XOnlineMessageGetPropId(tag)        (BYTE)((WORD)(tag) & 0xFF)
#define XOnlineMessageGetPropType(tag)      (BYTE)((WORD)(tag) >> 8)

//
// Message Property IDs
// Property IDs should adhere to the following ranges:
//
// Range           Purpose
// 0x00-0x7F       Reserved for use by titles
// 0x80-0xBF       Reserved for use by Microsoft for non-global properties
// 0xC0-0xFF       Reserved for use by Microsoft for properties that span all message types
#define XONLINE_MSG_PROP_ID_BUILTIN        0x80 // Used for properties defined by Microsoft
#define XONLINE_MSG_PROP_ID_GLOBAL         0x40 // Used for properties that can span all message types

//@@BEGIN_MSINTERNAL
//
// Message IDs
//
#define XONLINE_MSG_ID_SEND_FAILED         0x80000000 // NOTE: This high bit must not be used so that send can use it to return failed HRESULTs
#define XONLINE_MSG_ID_SYSTEM_MESSAGE      0x40000000 // A message sent by the Live service or a publisher
#define XONLINE_MSG_ID_TRANSIENT_MESSAGE   0x20000000 // A special type of message that goes away when the sender goes offline
#define XONLINE_MSG_ID_BASE_MASK           0x00FFFFFF
#define XONLINE_MSG_ID_RESERVED_MASK       0x1F000000

#define IsMsgTransient( msgid ) ( ( msgid ) & XONLINE_MSG_ID_TRANSIENT_MESSAGE )

//
// Message Notifications (Internal)
//
#define XONLINE_MSG_NOTIFICATION_FLAG_SAME_TITLE         0x000001
#define XONLINE_MSG_NOTIFICATION_FLAG_SAME_PUBLISHER     0x000002
#define XONLINE_MSG_NOTIFICATION_FLAG_INVITE_FROM_FRIEND 0x000004
#define XONLINE_MSG_NOTIFICATION_FLAG_HAS_VOICE          0x000008
#define XONLINE_MSG_NOTIFICATION_FLAG_HAS_TEXT           0x000010
#define XONLINE_MSG_NOTIFICATION_FLAG_ALT_TITLE          0x000020
#define XONLINE_MSG_NOTIFICATION_FLAG_TITLE_RESERVED     0xFF0000
#define XONLINE_MSG_NOTIFICATION_FLAG_RESERVED           0x00FFC0

#pragma pack(push, 1)
struct Q_MESSAGE_NOTIFICATION
{
    DWORD dwTypeAndFlags; // The upper byte is the message type
};

#define XOnlineMessageNotificationGetMsgType( dwTypeAndFlags ) (BYTE)( ( dwTypeAndFlags ) >> 24 )
#define XOnlineMessageNotificationGetFlags( dwTypeAndFlags ) (DWORD)( ( dwTypeAndFlags ) & 0x00FFFFFF )

typedef struct Q_MESSAGE_NOTIFICATION XONLINE_MESSAGE_NOTIFICATION;
#pragma pack(pop)

//@@END_MSINTERNAL

//
// Message Types
//
// A message type establishes the purpose of the message and the properties that
// are required for a message of that type.
//
#define XONLINE_MSG_TYPE_TITLE_CUSTOM           ((BYTE) 1) // context: title defined;    required props: title defined
#define XONLINE_MSG_TYPE_FRIEND_REQUEST         ((BYTE) 2) // context: 0;                required props: none
#define XONLINE_MSG_TYPE_GAME_INVITE            ((BYTE) 3) // context: see msg flags;    required props: XONLINE_MSG_PROP_SESSION_ID for Xbox, XONLINE_MSG_PROP_SESSION_DESCRIPTION, XONLINE_MSG_PROP_SESSION_HOST_XNADDR, XONLINE_MSG_PROP_SESSION_HOST_KEY in addition for Xenon.
#define XONLINE_MSG_TYPE_TEAM_RECRUIT           ((BYTE) 4) // context: inviting team ID; required props: none
#define XONLINE_MSG_TYPE_COMP_REMINDER          ((BYTE) 5) // context: comp event ID;    required props: XONLINE_MSG_PROP_COMP_NAME, XONLINE_MSG_PROP_COMP_EVENT_START
#define XONLINE_MSG_TYPE_COMP_REQUEST           ((BYTE) 6) // context: comp entity ID;   required props: XONLINE_MSG_PROP_COMP_NAME, XONLINE_MSG_PROP_COMP_START, XONLINE_MSG_PROP_COMP_REG_CLOSE
#define XONLINE_MSG_TYPE_LIVE_MESSAGE           ((BYTE) 7) // context: 0                 required props: XONLINE_MSG_PROP_SYSTEM_TEXT
#define XONLINE_MSG_TYPE_PERSONAL_MESSAGE       ((BYTE) 8) // context: 0                 required props: XONLINE_MSG_PROP_TEXT, XONLINE_MSG_PROP_VOICE_DATA.
#define XONLINE_MSG_TYPE_VIDEO_MESSAGE          ((BYTE) 9) // context: 0                 required props: XONLINE_MSG_PROP_TEXT, XONLINE_MSG_PROP_VIDEO_DATA
#define XONLINE_MSG_TYPE_QUICK_CHAT_INVITE      ((BYTE) 10) // context: 0
#define XONLINE_MSG_TYPE_VIDEO_CHAT_INVITE      ((BYTE) 11) // context: 0
#define XONLINE_MSG_TYPE_PARTY_CHAT_INVITE      ((BYTE) 12) // context: 0

//
// Global property tags, allowed in any message type
//

// All message types can contain a voice attachment specified in the following properties.  All three
// of the following properties should be specified together.  The XONLINE_MSG_FLAG_HAS_VOICE message
// flag can be used to test for the presence of these properties before the message details have been
// retrieved.
#define XONLINE_MSG_PROP_VOICE_DATA               XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_ATTACHMENT, XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 1)
#define XONLINE_MSG_PROP_VOICE_DATA_CODEC         XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I2,         XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 2)
#define XONLINE_MSG_PROP_VOICE_DATA_DURATION      XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I4,         XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 3)

// All message types can contain a text summary specified in the following properties.  Both
// of the following properties should be specified together.  The XONLINE_MSG_FLAG_HAS_TEXT message
// flag can be used to test for the presence of these properties before the message details have been
// retrieved.  The text should be 256 characters or less and may be used by Live anywhere that a text
// summary of the message is useful, such as in a Messenger Alert, on the web, or in the Dashboard.
#define XONLINE_MSG_PROP_TEXT                     XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_STRING,     XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 4)
#define XONLINE_MSG_PROP_TEXT_LANGUAGE            XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I4,         XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 5)

// All message types can contain a photo attachment in the following properties.  Both
// of the following properties should be specified together.  The XONLINE_MSG_FLAG_HAS_PHOTO message
// flag can be used to test for the presence of these properties before the message details have been
// retrieved.
#define XONLINE_MSG_PROP_PHOTO_DATA               XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_ATTACHMENT, XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 6)
#define XONLINE_MSG_PROP_PHOTO_DATA_CODEC         XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I2,         XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 7)


// The subject is a UNICODE array of fixed length.
#define XONLINE_MAX_SUBJECT_SIZE                  20

//
//Video Message Properties
//
#define XONLINE_MSG_PROP_VIDEO_FRAME_DATA         XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_ATTACHMENT, XONLINE_MSG_PROP_ID_BUILTIN | 1)
#define XONLINE_MSG_PROP_VIDEO_FRAME_CODEC        XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I2,         XONLINE_MSG_PROP_ID_BUILTIN | 2)           //This defines the First Frame of the Video as JPG, BMP…etc if we wanted to show the First Frame of the Video in the HUD.
#define XONLINE_MSG_PROP_VIDEO_DATA               XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_ATTACHMENT, XONLINE_MSG_PROP_ID_BUILTIN | 3)
#define XONLINE_MSG_PROP_VIDEO_DATA_CODEC         XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I2,         XONLINE_MSG_PROP_ID_BUILTIN | 4)
#define XONLINE_MSG_PROP_VIDEO_DATA_DURATION      XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I4,         XONLINE_MSG_PROP_ID_BUILTIN | 5)



//
// Invite message properties
//
#define XONLINE_MSG_PROP_SESSION_ID               XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I8,         XONLINE_MSG_PROP_ID_BUILTIN | 1)
#define XONLINE_MSG_PROP_SESSION_DESCRIPTION      XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_STRING,     XONLINE_MSG_PROP_ID_BUILTIN | 2)
#define XONLINE_MSG_PROP_SESSION_HOST_XNADDR      XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I8,         XONLINE_MSG_PROP_ID_BUILTIN | 3)
#define XONLINE_MSG_PROP_SESSION_HOST_KEY         XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I8,         XONLINE_MSG_PROP_ID_BUILTIN | 4)

//
// Custom message properties
//
#define XONLINE_MSG_PROP_GAME_MESSAGE             XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_STRING,     XONLINE_MSG_PROP_ID_BUILTIN | 1)
#define XONLINE_MSG_PROP_PLAYER_MESSAGE           XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_STRING,     XONLINE_MSG_PROP_ID_BUILTIN | 2)
#define XONLINE_MSG_PROP_CUSTOM_ACTIONS           XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_BINARY,     XONLINE_MSG_PROP_ID_BUILTIN | 3)
#define XONLINE_MSG_PROP_CUSTOM_PAYLOAD           XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_BINARY,     XONLINE_MSG_PROP_ID_BUILTIN | 4)

//
// Live system message properties
//
#define XONLINE_MSG_PROP_SYSTEM_TEXT              XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_STRING_ID,  XONLINE_MSG_PROP_ID_BUILTIN | 1)

//
// Team Recruit message properties
//
#define XONLINE_MSG_PROP_TEAM_NAME                XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_STRING,     XONLINE_MSG_PROP_ID_BUILTIN | 1)

//
// Competitions message properties
//
#define XONLINE_MSG_PROP_COMP_DATASET             XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I4,         XONLINE_MSG_PROP_ID_BUILTIN | 0x1 )
#define XONLINE_MSG_PROP_COMP_NAME                XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_STRING,     XONLINE_MSG_PROP_ID_BUILTIN | 0x2 )
#define XONLINE_MSG_PROP_COMP_START               XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_FILETIME,   XONLINE_MSG_PROP_ID_BUILTIN | 0x3 )
#define XONLINE_MSG_PROP_COMP_ROUND               XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I2,         XONLINE_MSG_PROP_ID_BUILTIN | 0x4 )
#define XONLINE_MSG_PROP_COMP_OPPONENT            XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_STRING_ID,  XONLINE_MSG_PROP_ID_BUILTIN | 0x5 )
#define XONLINE_MSG_PROP_COMP_ADMIN               XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I8,         XONLINE_MSG_PROP_ID_BUILTIN | 0x6 )
#define XONLINE_MSG_PROP_COMP_REG_CLOSE           XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_FILETIME,   XONLINE_MSG_PROP_ID_BUILTIN | 0x7 )
#define XONLINE_MSG_PROP_COMP_PRIVATE_SLOTS       XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I2,         XONLINE_MSG_PROP_ID_BUILTIN | 0x8 )
#define XONLINE_MSG_PROP_COMP_PUBLIC_SLOTS        XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I2,         XONLINE_MSG_PROP_ID_BUILTIN | 0x9 )
#define XONLINE_MSG_PROP_COMP_UNITS               XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I2,         XONLINE_MSG_PROP_ID_BUILTIN | 0xA )
#define XONLINE_MSG_PROP_COMP_INTERVAL            XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I2,         XONLINE_MSG_PROP_ID_BUILTIN | 0xB )
#define XONLINE_MSG_PROP_COMP_DAYMASK             XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I2,         XONLINE_MSG_PROP_ID_BUILTIN | 0xC )
#define XONLINE_MSG_PROP_COMP_DESCRIPTION         XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_STRING,     XONLINE_MSG_PROP_ID_BUILTIN | 0xD )
#define XONLINE_MSG_PROP_COMP_URL                 XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_STRING,     XONLINE_MSG_PROP_ID_BUILTIN | 0xE )
#define XONLINE_MSG_PROP_COMP_EVENT_ID            XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I8,         XONLINE_MSG_PROP_ID_BUILTIN | 0x10 )
#define XONLINE_MSG_PROP_COMP_EVENT_START         XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_FILETIME,   XONLINE_MSG_PROP_ID_BUILTIN | 0x11 )

//
// Voice Codec types (values for XONLINE_MSG_PROP_VOICE_DATA_CODEC)
//
#define XONLINE_PROP_VOICE_DATA_CODEC_WMAVOICE_V90      1
#define ONLINE_PROP_VOICE_DATA_CODEC_SASE3200           2

//
// Photo Codec types (values for XONLINE_MSG_PROP_PHOTO_DATA_CODEC)
//
#define XONLINE_PROP_PHOTO_DATA_CODEC_PNG                 1

//
//Personal Message Properties
//None beyond the text and voice stuff above:
//

//
//Quick Chat Invite Properties.
//
#define XONLINE_HUD_MSG_PROP_VOICECHAT_PORT       XONLINE_MSG_PROP_TAG(XONLINE_MSG_PROP_TYPE_I2,            XONLINE_MSG_PROP_ID_BUILTIN | 0x1 )

//@@BEGIN_MSINTERNAL
//
// Message Details
// Messaging property definitions should be something titles never
// access directly so that the contents are free to change in the
// future.
//
#pragma pack(push, 1)
typedef struct _XMSG_DETAILS
{
    WORD wPropCount;
    WORD cbData; // This is redundant with cbDetails in Q_MESSAGE_SUMMARY, but makes life easier for C# protocol parsing logic

    // XMSG_PROPERTY rgProperties[wPropCount]; // Property descriptors
    // BYTE rgbData[cbData]; // Property data

} XMSG_DETAILS, *PXMSG_DETAILS;

typedef struct _XMSG_PROPERTY
{
    WORD wPropTag;    // This property's type and unique identifier
    union
    {
        WORD wPropOffset; // The offset from the start of rgbData of this property's data
        WORD wData; // For type XONLINE_MSG_PROP_TYPE_I2 this contains the actual data
        BYTE bData; // For type XONLINE_MSG_PROP_TYPE_I1 and XONLINE_MSG_PROP_TYPE_BOOL this contains the actual data
    };

} XMSG_PROPERTY, *PXMSG_PROPERTY;

typedef struct _XMSG_PROPERTY_BINARY
{
    WORD cbData;
    // BYTE rgbData[cbData];

} XMSG_PROPERTY_BINARY, *PXMSG_PROPERTY_BINARY;

typedef struct _XMSG_PROPERTY_STRING
{
    WORD cbString;
    // char szString[cbString];

} XMSG_PROPERTY_STRING, *PXMSG_PROPERTY_STRING;

typedef struct _XMSG_PROPERTY_ATTACHMENT
{
    DWORD cbAttach;
    DWORD dwAttachFlags;
    DWORD cbAttachUrl;
    // char szAttachUrl[cbAttachUrl];

} XMSG_PROPERTY_ATTACHMENT, *PXMSG_PROPERTY_ATTACHMENT;

#pragma pack(pop)

//
// These defines the possibles relationships between a console and a user
//
#define XONLINE_PRESENCE_LOGON_KNOWN_CONSOLE            0
#define XONLINE_PRESENCE_LOGON_FIRST_TIME_CONSOLE       1
#define XONLINE_PRESENCE_LOGON_FIRST_TIME_LIVE          2

//@@END_MSINTERNAL



//
// XOnline Matchmaking
//

typedef struct _XONLINE_ATTRIBUTE {
    DWORD dwAttributeID;
    BOOL fChanged;
    union {
        struct {
            ULONGLONG      qwValue;
        } integer;
        struct {
            LPWSTR         lpValue;
        } string;
        struct {
            PVOID          pvValue;
            DWORD          dwLength;
        } blob;
    } info;
} XONLINE_ATTRIBUTE, *PXONLINE_ATTRIBUTE;

typedef struct _XONLINE_ATTRIBUTE_SPEC {
    DWORD            dwType;
    DWORD            dwLength;
} XONLINE_ATTRIBUTE_SPEC, *PXONLINE_ATTRIBUTE_SPEC;

#define X_MAX_STRING_ATTRIBUTE_LEN         400
#define X_MAX_BLOB_ATTRIBUTE_LEN           800

//@@BEGIN_MSINTERNAL
#define X_ATTRIBUTE_SCOPE_MASK             0x80000000
#define X_ATTRIBUTE_SCOPE_GLOBAL           0x80000000
//@@END_MSINTERNAL
#define X_ATTRIBUTE_SCOPE_TITLE_SPECIFIC   0x00000000

#define X_ATTRIBUTE_DATATYPE_MASK          0x00F00000
#define X_ATTRIBUTE_DATATYPE_INTEGER       0x00000000
#define X_ATTRIBUTE_DATATYPE_STRING        0x00100000
#define X_ATTRIBUTE_DATATYPE_BLOB          0x00200000
#define X_ATTRIBUTE_DATATYPE_NULL          0x00F00000

#define X_ATTRIBUTE_ID_MASK                0x0000FFFF

//@@BEGIN_MSINTERNAL

#define X_ATTRIBUTE_TYPE_MASK              0x0F000000
#define X_ATTRIBUTE_TYPE_SESSION           0x00000000
#define X_ATTRIBUTE_TYPE_PARAM             0x02000000
#define X_ATTRIBUTE_TYPE_BUILTIN           0x03000000
#define X_ATTRIBUTE_TYPE_CONSTANT          0x05000000

#define X_ATTRIBUTE_RESERVED               ~(X_ATTRIBUTE_SCOPE_MASK | \
                                             X_ATTRIBUTE_DATATYPE_MASK | \
                                             X_ATTRIBUTE_TYPE_MASK | \
                                             X_ATTRIBUTE_ID_MASK)

// NOTE: Changing these values impacts both the client and the server.
#define X_MATCH_MAX_QUERY_PARAMS           30
#define X_MATCH_MAX_QUERY_RESULTS          50
#define X_MATCH_MAX_TITLE_SCHEMA_ATTRS     50
#define X_MATCH_MAX_ATTRIBUTE_DATA         4096

#pragma pack(push, 1)

// NOTE: The client doesn't use this at all
typedef struct _XMATCH_SEARCHRESULT_HEADER
{
    DWORD               dwMessageLength;
    USHORT              nNumSearchResults;
    USHORT              fFlags;             // Unused, always zero
    DWORD               dwLoggingThreshold; // Unused, always zero
} XMATCH_SEARCHRESULT_HEADER, *PXMATCH_SEARCHRESULT_HEADER;

typedef struct _XMATCH_SEARCHRESULT
{
    DWORD     dwResultLength;
    XNKID     SessionID;
    XNADDR    HostAddress;
    XNKEY     KeyExchangeKey;
    DWORD     dwPublicOpen;
    DWORD     dwPrivateOpen;
    DWORD     dwPublicFilled;
    DWORD     dwPrivateFilled;
    DWORD     dwNumAttributes;
} XMATCH_SEARCHRESULT, *PXMATCH_SEARCHRESULT;

#pragma pack(pop)

//@@END_MSINTERNAL


//
// Teams
//

#define XONLINE_MAX_TEAM_COUNT                   8
#define XONLINE_MAX_TEAM_MEMBER_COUNT            100

//
// Unicode zero-teminated strings length
//

#define XONLINE_MAX_TEAM_NAME_SIZE               16
#define XONLINE_MAX_TEAM_DESCRIPTION_SIZE        256
#define XONLINE_MAX_TEAM_MOTTO_SIZE              256
#define XONLINE_MAX_TEAM_URL_SIZE                256

//
// Custom data (bytes)
//

#define XONLINE_MAX_TEAM_DATA_SIZE               100
#define XONLINE_MAX_TEAM_MEMBER_DATA_SIZE        100


//@@BEGIN_MSINTERNAL

// ********************************************************************
// Internal structures and functions begin here
// ********************************************************************

// ====================================================================
// Internal API hresults
//

#define XONLINE_S_ACCOUNTS_NAME_TAKEN                              _HRESULT_TYPEDEF_(0x00000010L)

#define XONLINE_E_ACCOUNTS_NAME_TAKEN                              _HRESULT_TYPEDEF_(0x80154000L)
#define XONLINE_E_ACCOUNTS_INVALID_USER                            _HRESULT_TYPEDEF_(0x80154002L)
#define XONLINE_E_ACCOUNTS_BAD_CREDIT_CARD                         _HRESULT_TYPEDEF_(0x80154003L)
#define XONLINE_E_ACCOUNTS_BAD_BILLING_ADDRESS                     _HRESULT_TYPEDEF_(0x80154004L)
#define XONLINE_E_ACCOUNTS_ACCOUNT_BANNED                          _HRESULT_TYPEDEF_(0x80154005L)
#define XONLINE_E_ACCOUNTS_PERMISSION_DENIED                       _HRESULT_TYPEDEF_(0x80154006L)
#define XONLINE_E_ACCOUNTS_INVALID_VOUCHER                         _HRESULT_TYPEDEF_(0x80154007L)
#define XONLINE_E_ACCOUNTS_DATA_CHANGED                            _HRESULT_TYPEDEF_(0x80154008L) // unexpected modifications made during request.  commit is aborted to avoid overwriting modifcations.
#define XONLINE_E_ACCOUNTS_VOUCHER_ALREADY_USED                    _HRESULT_TYPEDEF_(0x80154009L)
#define XONLINE_E_ACCOUNTS_OPERATION_BLOCKED                       _HRESULT_TYPEDEF_(0x8015400AL)
#define XONLINE_E_ACCOUNTS_POSTAL_CODE_REQUIRED                    _HRESULT_TYPEDEF_(0x8015400BL)
#define XONLINE_E_ACCOUNTS_TRY_AGAIN_LATER                         _HRESULT_TYPEDEF_(0x8015400CL)
#define XONLINE_E_ACCOUNTS_NOT_A_RENEWAL_OFFER                     _HRESULT_TYPEDEF_(0x8015400DL)
#define XONLINE_E_ACCOUNTS_RENEWAL_IS_LOCKED                       _HRESULT_TYPEDEF_(0x8015400EL)
#define XONLINE_E_ACCOUNTS_VOUCHER_REQUIRED                        _HRESULT_TYPEDEF_(0x8015400FL)
#define XONLINE_E_ACCOUNTS_ALREADY_DEPROVISIONED                   _HRESULT_TYPEDEF_(0x80154010L)
#define XONLINE_E_ACCOUNTS_INVALID_PRIVILEGE                       _HRESULT_TYPEDEF_(0x80154011L)
#define XONLINE_E_ACCOUNTS_INVALID_SIGNED_PASSPORT_PUID            _HRESULT_TYPEDEF_(0x80154012L)
#define XONLINE_E_ACCOUNTS_PASSPORT_ALREADY_LINKED                 _HRESULT_TYPEDEF_(0x80154013L)


#define XONLINE_USER_SIGNATURE_LENGTH           8

#define XONLINE_USERDOMAIN_SIZE                 20
#define XONLINE_MAX_USERDOMAIN_LENGTH           (XONLINE_USERDOMAIN_SIZE - 1)
#define XONLINE_KERBEROSREALM_SIZE              24
#define XONLINE_MAX_KERBEROSREALM_LENGTH        (XONLINE_KERBEROSREALM_SIZE - 1)

#define XONLINE_KEY_LENGTH                      16

typedef struct {

    XUID xuid;
    CHAR gamertag[XONLINE_GAMERTAG_SIZE];
    DWORD dwUserOptions;
    BYTE passcode[XONLINE_PASSCODE_LENGTH];

    //
    // The following 5 fields are marked as reserved in the public structure
    // The combined size should add up to XONLINE_USER_RESERVED_SIZE
    //
    CHAR domain[XONLINE_USERDOMAIN_SIZE];
    CHAR kerberosRealm[XONLINE_KERBEROSREALM_SIZE];
    BYTE key[XONLINE_KEY_LENGTH];
    DWORD dwSignatureTime;
    BYTE signature[XONLINE_USER_SIGNATURE_LENGTH];

    HRESULT hr;
} XONLINEP_USER, *PXONLINEP_USER;

//
// Internal errors code to forward info within the client logon process
//
#define XONLINE_E_LOGON_NO_IP_ADDRESS                  _HRESULT_TYPEDEF_(0x80151901L)
#define XONLINE_E_LOGON_NO_DNS_SERVICE                 _HRESULT_TYPEDEF_(0x80151902L)
#define XONLINE_E_LOGON_DNS_LOOKUP_FAILED              _HRESULT_TYPEDEF_(0x80151903L)
#define XONLINE_E_LOGON_DNS_LOOKUP_TIMEDOUT            _HRESULT_TYPEDEF_(0x80151904L)
#define XONLINE_E_LOGON_INVALID_XBOX_ONLINE_INFO       _HRESULT_TYPEDEF_(0x80151905L)
#define XONLINE_E_LOGON_MACS_FAILED                    _HRESULT_TYPEDEF_(0x80151906L)
#define XONLINE_E_LOGON_MACS_TIMEDOUT                  _HRESULT_TYPEDEF_(0x80151907L)
#define XONLINE_E_LOGON_AUTHENTICATION_FAILED          _HRESULT_TYPEDEF_(0x80151908L)
#define XONLINE_E_LOGON_AUTHENTICATION_TIMEDOUT        _HRESULT_TYPEDEF_(0x80151909L)
#define XONLINE_E_LOGON_AUTHORIZATION_FAILED           _HRESULT_TYPEDEF_(0x8015190AL)
#define XONLINE_E_LOGON_AUTHORIZATION_TIMEDOUT         _HRESULT_TYPEDEF_(0x8015190BL)
#define XONLINE_E_LOGON_XBOX_ACCOUNT_INVALID           _HRESULT_TYPEDEF_(0x8015190CL)
#define XONLINE_E_LOGON_XBOX_ACCOUNT_BANNED            _HRESULT_TYPEDEF_(0x8015190DL)
#define XONLINE_E_LOGON_SG_SERVICE_FAILED              _HRESULT_TYPEDEF_(0x8015190EL)
#define XONLINE_E_LOGON_PRESENCE_SERVICE_FAILED        _HRESULT_TYPEDEF_(0x8015190FL)
#define XONLINE_E_LOGON_PRESENCE_SERVICE_TIMEDOUT      _HRESULT_TYPEDEF_(0x80151910L)
#define XONLINE_E_LOGON_TIMEDOUT                       _HRESULT_TYPEDEF_(0x80151911L)
#define XONLINE_E_LOGON_UNKNOWN_TITLE                  _HRESULT_TYPEDEF_(0x80151912L)
#define XONLINE_E_LOGON_INTERNAL_ERROR                 _HRESULT_TYPEDEF_(0x80151913L)
#define XONLINE_E_LOGON_MACHINE_AUTHENTICATION_FAILED  _HRESULT_TYPEDEF_(0x80151914L)
#define XONLINE_E_LOGON_TGT_REVOKED                    _HRESULT_TYPEDEF_(0x80151915L)
#define XONLINE_E_LOGON_CACHE_MISS                     _HRESULT_TYPEDEF_(0x80151916L)
#define XONLINE_E_LOGON_NOT_UPNP_NAT                   _HRESULT_TYPEDEF_(0x80151917L)
#define XONLINE_E_LOGON_INCONCLUSIVE_UPNP_NAT          _HRESULT_TYPEDEF_(0x80151918L)
#define XONLINE_E_LOGON_UPNP_NAT_HARD_FAILURE          _HRESULT_TYPEDEF_(0x80151919L)
#define XONLINE_E_LOGON_UPNP_PORT_UNAVAILABLE          _HRESULT_TYPEDEF_(0x8015191AL)
#define XONLINE_E_LOGON_PPLOGIN_OFFLINE                _HRESULT_TYPEDEF_(0x8015191BL)
#define XONLINE_E_LOGON_KERBEROS_BIND_FAILURE          _HRESULT_TYPEDEF_(0x8015191CL)
#define XONLINE_E_LOGON_LIVE_PORT_UNAVAILABLE          _HRESULT_TYPEDEF_(0x8015191DL)
#define XONLINE_E_LOGON_LIVE_PORT_OVERRIDE_UNAVAILABLE _HRESULT_TYPEDEF_(0x8015191EL)
#define XONLINE_E_LOGON_SG_SERVICE_NIC_MISMATCH        _HRESULT_TYPEDEF_(0x8015191FL)
#define XONLINE_E_LOGON_WLID_XUID_MISMATCH             _HRESULT_TYPEDEF_(0x80151920L)
#define XONLINE_E_LOGON_SU_MANIFEST_MISMATCH           _HRESULT_TYPEDEF_(0x80151921L)
#define XONLINE_E_LOGON_SU_FLASH_MISMATCH              _HRESULT_TYPEDEF_(0x80151922L)
#define XONLINE_E_LOGON_SYSTEM_UPDATE_REQUIRED         _HRESULT_TYPEDEF_(0x80151923L)
#define XONLINE_E_LOGON_UPDATE_NOT_PROPPED             _HRESULT_TYPEDEF_(0x80151924L)
#define XONLINE_E_LOGON_LIVEHIVE_FAILED                _HRESULT_TYPEDEF_(0x80151925L)
#define XONLINE_E_LOGON_INVALID_CONSOLE_ID             _HRESULT_TYPEDEF_(0x80151926L)
#define XONLINE_E_LOGON_XBOX_ACCOUNT_BANNED_TEMP       _HRESULT_TYPEDEF_(0x80151927L)
#define XONLINE_E_LOGON_XBOX_ACCOUNT_BANNED_REPAIR     _HRESULT_TYPEDEF_(0x80151928L)
#define XONLINE_E_LOGON_DUPLICATE_CONSOLE_ID           _HRESULT_TYPEDEF_(0x80151929L)
#define XONLINE_E_LOGON_MISSING_CONSOLE_ID             _HRESULT_TYPEDEF_(0x8015192AL)
#define XONLINE_E_LOGON_XBOX_ACCOUNT_TITLE_BANNED      _HRESULT_TYPEDEF_(0x8015192BL)
#define XONLINE_E_LOGON_XBOX_ACCOUNT_TITLE_BANNED_TEMP _HRESULT_TYPEDEF_(0x8015192CL)

#define XOnlineIsPrivateLogonHR( hr ) (((hr) & 0xFFFFFF00L) == 0x80151900L)

//
// If 2 or 3 bits are used in any status flag, then the meaning is as follows
//
#define XONLINE_LOGON_STATUS_INITIAL                             0x0
#define XONLINE_LOGON_STATUS_START                               0x1
#define XONLINE_LOGON_STATUS_SUCCESS                             0x2
#define XONLINE_LOGON_STATUS_FAIL                                0x3
#define XONLINE_LOGON_STATUS_SOCKET_FAIL                         0x4
#define XONLINE_LOGON_STATUS_RECV_FAIL                           0x5
#define XONLINE_LOGON_STATUS_MEMORY_FAIL                         0x6
#define XONLINE_LOGON_STATUS_TIMEOUT_FAIL                        0x7

//
// Meaning of bits on the Online Logon Status DWORD
//
#define XONLINE_LOGON_STATUS_XNET_FAILED                            0x00000001
#define XONLINE_LOGON_STATUS_EEPROM_FAILED                          0x00000002
#define XONLINE_LOGON_STATUS_GENEALOGY_FAILED                       0x00000004
#define XONLINE_LOGON_STATUS_OUT_OF_MEMORY                          0x00000008
#define XONLINE_LOGON_STATUS_USER_KEY_INCORRECT                     0x00000010

#define XONLINE_LOGON_STATUS_UPNP_EXCHANGE                          0x00000060
#define XONLINE_LOGON_STATUS_UPNP_EXCHANGE_SHIFT                    5

#define XONLINE_LOGON_STATUS_MACS_EXCHANGE                          0x00000380
#define XONLINE_LOGON_STATUS_MACS_EXCHANGE_SHIFT                    7

#define XONLINE_LOGON_STATUS_AS_EXCHANGE                            0x00001C00
#define XONLINE_LOGON_STATUS_AS_EXCHANGE_SHIFT                      10

#define XONLINE_LOGON_STATUS_TGS_EXCHANGE                           0x0000E000
#define XONLINE_LOGON_STATUS_TGS_EXCHANGE_SHIFT                     13

#define XONLINE_LOGON_STATUS_MACS_DNS_LOOKUP                        0x00030000
#define XONLINE_LOGON_STATUS_MACS_DNS_LOOKUP_SHIFT                  16

#define XONLINE_LOGON_STATUS_AS_DNS_LOOKUP                          0x000C0000
#define XONLINE_LOGON_STATUS_AS_DNS_LOOKUP_SHIFT                    18

#define XONLINE_LOGON_STATUS_TGS_DNS_LOOKUP                         0x00300000
#define XONLINE_LOGON_STATUS_TGS_DNS_LOOKUP_SHIFT                   20

#define XONLINE_LOGON_STATUS_MACHINE_ACCOUNT_LOOKUP                 0x00C00000
#define XONLINE_LOGON_STATUS_MACHINE_ACCOUNT_LOOKUP_SHIFT           22

#define XONLINE_LOGON_STATUS_COMBINED_TICKET_CACHE                  0x03000000
#define XONLINE_LOGON_STATUS_COMBINED_TICKET_CACHE_SHIFT            24

#define XONLINE_LOGON_STATUS_SERVICE_TICKET_CACHE                   0x0C000000
#define XONLINE_LOGON_STATUS_SERVICE_TICKET_CACHE_SHIFT             26

#define XONLINE_LOGON_STATUS_SG_EXCHANGE                            0x30000000
#define XONLINE_LOGON_STATUS_SG_EXCHANGE_SHIFT                      28

#define XONLINE_LOGON_STATUS_PRESENCE_EXCHANGE                      0xC0000000
#define XONLINE_LOGON_STATUS_PRESENCE_EXCHANGE_SHIFT                30

//
// Macro to set a status field
//
#define XOnlineSetLogonStatus( dwStatus, field, status ) (dwStatus = ((dwStatus) & ~(field)) | ((status) << field##_SHIFT));
#define XOnlineGetLogonStatus( dwStatus, field ) (((dwStatus) & (field)) >> field##_SHIFT)

#define XONLINE_UPNP_NAT_SERVICE                ((DWORD)0xFFFFFFFF)

//
// Current protocol versions for services
//
#define MAKE_DWORD_VERSION(major, minor) \
            ((((DWORD)(major)) << 16) | (minor))

#define XONLINE_PRESENCE_SERVICE_VER            MAKE_DWORD_VERSION(1, 0) //  1 = XONLINE_PRESENCE_SERVICE
#define XONLINE_STRING_SERVICE_VER              MAKE_DWORD_VERSION(1, 0) //  2 = XONLINE_STRING_SERVICE
#define XONLINE_AUTO_UPDATE_SERVICE_VER         MAKE_DWORD_VERSION(1, 0) //  3 = XONLINE_AUTO_UPDATE_SERVICE
#define XONLINE_BASE_SUBSCRIPTION_SERVICE_VER   MAKE_DWORD_VERSION(1, 0) //  4 = XONLINE_BASE_SUBSCRIPTION_SERVICE, XONLINE_CONTENT_AVAILABLE_SERVICE
#define XONLINE_USER_ACCOUNT_SERVICE_VER        MAKE_DWORD_VERSION(1, 0) //  5 = XONLINE_USER_ACCOUNT_SERVICE
#define XONLINE_MATCHMAKING_SERVICE_VER         MAKE_DWORD_VERSION(1, 0) //  6 = XONLINE_MATCHMAKING_SERVICE
#define XONLINE_STATISTICS_SERVICE_VER          MAKE_DWORD_VERSION(1, 0) //  7 = XONLINE_STATISTICS_SERVICE
#define XONLINE_FEEDBACK_SERVICE_VER            MAKE_DWORD_VERSION(1, 0) //  8 = XONLINE_FEEDBACK_SERVICE
#define XONLINE_BILLING_OFFERING_SERVICE_VER    MAKE_DWORD_VERSION(1, 0) //  9 = XONLINE_BILLING_OFFERING_SERVICE, XONLINE_NICKNAME_VERIFICATION_SERVICE
#define XONLINE_LISTS_SERVICE_VER               MAKE_DWORD_VERSION(1, 0) // 10 = XONLINE_LISTS_SERVICE
#define XONLINE_TOU_SERVICE_VER                 MAKE_DWORD_VERSION(1, 0) // 11 = XONLINE_TOU_SERVICE
#define XONLINE_SIGNATURE_SERVICE_VER           MAKE_DWORD_VERSION(1, 0) // 12 = XONLINE_SIGNATURE_SERVICE
#define XONLINE_QUERY_SERVICE_VER               MAKE_DWORD_VERSION(1, 0) // 13 = XONLINE_QUERY_SERVICE
#define XONLINE_NAME_RESOLUTION_SERVICE_VER     MAKE_DWORD_VERSION(1, 0) // 14 = XONLINE_NAME_RESOLUTION_SERVICE
#define XONLINE_STORAGE_SERVICE_VER             MAKE_DWORD_VERSION(1, 0) // 15 = XONLINE_STORAGE_SERVICE
#define XONLINE_ARBITRATION_SERVICE_VER         MAKE_DWORD_VERSION(1, 0) // 16 = XONLINE_ARBITRATION_SERVICE
#define XONLINE_USAGE_DATA_SERVICE_VER          MAKE_DWORD_VERSION(1, 0) // 17 = XONLINE_USAGE_DATA_SERVICE
#define XONLINE_MESSAGING_SERVICE_VER           MAKE_DWORD_VERSION(1, 0) // 18 = XONLINE_MESSAGING_SERVICE
#define XONLINE_TEAM_SERVICE_VER                MAKE_DWORD_VERSION(1, 0) // 19 = XONLINE_TEAM_SERVICE
#define XONLINE_NAT_TYPE_DETECTION_SERVICE_VER  MAKE_DWORD_VERSION(1, 0) // 20 = XONLINE_NAT_TYPE_DETECTION_SERVICE
#define XONLINE_LIVEINFO_SERVICE_VER            MAKE_DWORD_VERSION(1, 0) // 25 = XONLINE_LIVE_INFO_SERVICE
#define XONLINE_CONNECTION_SERVICE_VER          MAKE_DWORD_VERSION(1, 0) // 26 = XONLINE_CONNECTION_SERVICE

// Xbox Live specific kerberos errors (0x1000 - 0x1FFFF)

#define IS_KDC_XBOX_ERROR(err)  \
    (err >= 0x1000 && err <= 0x1FFFF)

#define KDC_ERR_XBOX_TOKEN_INVALID              ((DWORD)0x1000)   // Token is invalid
#define KDC_ERR_XBOX_TOKEN_BANNED               ((DWORD)0x1001)   // Token is banned
#define KDC_ERR_XBOX_TOKEN_USAGE_EXCEEDED       ((DWORD)0x1002)   // Token's usage exceeded
#define KDC_ERR_XBOX_TOKEN_IN_USE               ((DWORD)0x1003)   // Token used by different user

//
// These Services are for testing against the sgs
//
#define XONLINE_SG_SITE_1_AUTH_SERVICE          ((DWORD)129)
#define XONLINE_SG_SITE_2_AUTH_SERVICE          ((DWORD)130)

#define XONLINE_SG_SITE_1_TEST_SERVICE          ((DWORD)129)
#define XONLINE_SG_SITE_2_TEST_SERVICE          ((DWORD)130)


// ====================================================================
// XOnline Game Instrumentation
//

struct GI_CONTEXT
{
    DWORD id;
    DWORD value;
};


struct GI_PROPERTY
{
    DWORD id;   // encodes type, which denotes length of data following
    // BYTE rgbValue[];
};


// ====================================================================
// XOnline Presence & Notification
//

//
// Current version is v1.0
//
#define CURRENT_XPPROTOCOL_VER 0x00010000

//
// Various protocol related constants
//
#define MIN_PMSG_SIZE               4
#define MAX_PMSG_SIZE               0x10000 //~64k
#define MAX_HELLO_DESCRIPTION_LEN   80
#define MAX_ACCTNAME_BYTES          XONLINE_GAMERTAG_SIZE
#define MAX_TITLE_STATE_BYTES       32
#define MAX_NICKNAME_BYTES          24
#define MAX_BUDDIES                 100
#define MAX_BLOCKS                  250
#define MAX_PEER_SUBSCRIPTIONS      1000

// Constants for spliting state into the old notification message
#define MAX_NOT_TITLE_STATE_BYTES   8
#define MAX_NOT_NICKNAME_BYTES      24

// Messaging constants
#define MAX_RETURNED_USER_TITLES    100 // The maximum number of titles that QMSG_ENUM_TITLES will return
#define MAX_RETURNED_SYSTEM_MSGS    100 // The maximum number of messages that QMSG_ENUM_SYSTEM_MESSAGES will return
#define MAX_TRANSIENT_MESSAGES      25
#define MAX_PERSISTENT_MESSAGES     100
#define MAX_TOTAL_USER_MESSAGES     ( MAX_TRANSIENT_MESSAGES + MAX_PERSISTENT_MESSAGES )
#define INVITE_EXPIRATION_MINUTES   1440 // Invites expire after 1-day
#define FRIEND_REQUEST_EXPIRATION_MINUTES 43200 // Friend requests expire in 30 days
#define TEAM_RECRUIT_EXPIRATION_MINUTES   43200 // Team recruits expire in 30 days

typedef DWORD MSGTIME;
#define FT_MSGTIME_BEGIN 0x01C2B128BA2B4000 // 1/1/2003 - used for conversion between FILETIME and MSGTIME
#define FileTimeToMsgTime( pFileTime ) (MSGTIME)( ( *((ULONGLONG*)(pFileTime)) - FT_MSGTIME_BEGIN ) / 10000000 )
#define MsgTimeToFileTimeQW( msgTime ) ((ULONGLONG)(msgTime) * 10000000 + FT_MSGTIME_BEGIN)

// Team constants
#define MAX_TEAMS                   XONLINE_MAX_TEAM_COUNT
#define MAX_TEAM_NAME_CHAR          XONLINE_MAX_TEAM_NAME_SIZE
#define MAX_TEAM_NAME_BYTES         (XONLINE_MAX_TEAM_NAME_SIZE * sizeof(WCHAR))
#define MAX_TEAM_DESCRIPTION_CHAR   XONLINE_MAX_TEAM_DESCRIPTION_SIZE
#define MAX_TEAM_DESCRIPTION_BYTES  (MAX_TEAM_DESCRIPTION_CHAR * sizeof(WCHAR))
#define MAX_TEAM_MOTTO_CHAR         XONLINE_MAX_TEAM_MOTTO_SIZE
#define MAX_TEAM_MOTTO_BYTES        (MAX_TEAM_MOTTO_CHAR * sizeof(WCHAR))
#define MAX_TEAM_URL_CHAR           XONLINE_MAX_TEAM_URL_SIZE
#define MAX_TEAM_URL_BYTES          (MAX_TEAM_URL_CHAR * sizeof(WCHAR))
#define MAX_TEAM_DATA_BYTES         XONLINE_MAX_TEAM_DATA_SIZE
#define MAX_TEAM_MEMBER_DATA_BYTES  XONLINE_MAX_TEAM_MEMBER_DATA_SIZE



enum P_MSG_TYPES
{
    // Incoming messages
    PMSG_MIN_REQ_TYPE                   = 1000,
    PMSG_HELLO                          = 1000,
    PMSG_ALIVE                          = 1001,
    PMSG_SYNC                           = 1002,
    PMSG_REFRESH                        = 1003,
    PMSG_ADD                            = 1004,
    PMSG_DELETE                         = 1005,
    PMSG_ACCEPT                         = 1006,
    PMSG_REJECT                         = 1007,
    PMSG_BLOCK                          = 1008,
    PMSG_UNBLOCK                        = 1009,
    PMSG_INVITE                         = 1010,
    PMSG_CANCEL                         = 1011,
    PMSG_INVITE_ANSWER                  = 1012,
    PMSG_NICKNAME                       = 1013,
    PMSG_STATE                          = 1014,
    PMSG_DEAD_XBOX                      = 1015,
    PMSG_DEAD_SG                        = 1016,
    PMSG_ANNOUNCE                       = 1017,
    PMSG_SUBSCRIBED                     = 1018,
    PMSG_UNSUBSCRIBE                    = 1019,
    PMSG_ADDED                          = 1020,
    PMSG_ACCEPTED                       = 1021,
    PMSG_REMOVED                        = 1022,
    PMSG_KICK                           = 1023,
    PMSG_DEAD_USER                      = 1024,
    PMSG_ALIVE_2                        = 1025,
    PMSG_WEB_FRIENDS                    = 1026,
    PMSG_WEB_ALIVE                      = 1027,
    PMSG_WEB_ANNOUNCE                   = 1028,
    PMSG_WEB_SUBSCRIBED                 = 1029,
    PMSG_WEB_UNSUBSCRIBE                = 1030,
    PMSG_PEER_SESSION                   = 1031,
    PMSG_TEAM_LIST_TEAMS                = 1032,
    PMSG_TEAM_LIST_MEMBERS              = 1033,
    PMSG_TEAM_CREATE                    = 1034,
    PMSG_TEAM_DELETE                    = 1035,
    PMSG_TEAM_REMOVE                    = 1036,
    PMSG_TEAM_MANAGE_TEAM               = 1037,
    PMSG_TEAM_MANAGE_MEMBER             = 1038,
    PMSG_TEAM_RECRUIT                   = 1039,
    PMSG_TEAM_JOIN                      = 1040,
    PMSG_TEAM_GET_TICKET                = 1041,
    PMSG_PEER_SUBSCRIBE                 = 1042,
    PMSG_PEER_UNSUBSCRIBE               = 1043,
    PMSG_WATCH_START                    = 1044,
    PMSG_WATCH_STOP                     = 1045,
    PMSG_ADD_2                          = 1046,
    PMSG_INVITE_2                       = 1047,
    PMSG_ALIVE_INTERNAL                 = 1048,
    PMSG_STATE_2                        = 1049,
    PMSG_GET_STATE                      = 1050,
    PMSG_TEAM_CREATE_XE                 = 1051,
    PMSG_TEAM_MANAGE_TEAM_XE            = 1052,
    PMSG_ADD_AFFILIATES                 = 1053,
    PMSG_IS_AFFILIATE                   = 1054,
    PMSG_QUERY_AFFILIATES               = 1055,
    PMSG_GET_PRESENCE_INFO              = 1056,
    PMSG_PRESENCE_INFO_REPLY            = 1057,
    PMSG_INVALIDATE_USER                = 1058,
    PMSG_FIND_USER                      = 1059,
    PMSG_CHECK_TITLE_MESSAGES           = 1060,
    PMSG_TEAM_LIST_USER_TEAMS           = 1061,
    PMSG_USER_PRE_MIGRATION             = 1062,
    PMSG_USER_FULL_MIGRATION            = 1063,
    PMSG_LOGON_CHECK                    = 1064,
    PMSG_FIND_USERS                     = 1065,
    PMSG_ALIVE_INTERNAL_2               = 1066,
    PMSG_PEER_SUBSCRIBE_EX              = 1067,
    PMSG_PURGE_USER                     = 1068,
    PMSG_GET_FRIENDS_LIST               = 1069,
    PMSG_CONTINUATION                   = 1070,
    PMSG_CONNECTION_HEALTH              = 1071,
    PMSG_MAX_REQ_TYPE                   = 1071,

    // Outgoing messages
    PMSG_MIN_REPLY_TYPE                 = 1101,
    PMSG_ALIVE_REPLY                    = 1101,
    PMSG_SYNC_REPLY                     = 1102,
    PMSG_WEB_FRIENDS_REPLY              = 1103,
    PMSG_WEB_ALIVE_REPLY                = 1104,
    PMSG_PEER_SESSION_REPLY             = 1105,
    PMSG_INVITE_REPLY                   = 1106,
    PMSG_TEAM_LIST_TEAMS_REPLY          = 1107,
    PMSG_TEAM_LIST_MEMBERS_REPLY        = 1108,
    PMSG_TEAM_CREATE_REPLY              = 1109,
    PMSG_TEAM_DELETE_REPLY              = 1110,
    PMSG_TEAM_REMOVE_REPLY              = 1111,
    PMSG_TEAM_MANAGE_TEAM_REPLY         = 1112,
    PMSG_TEAM_MANAGE_MEMBER_REPLY       = 1113,
    PMSG_TEAM_RECRUIT_REPLY             = 1114,
    PMSG_TEAM_JOIN_REPLY                = 1115,
    PMSG_TEAM_GET_TICKET_REPLY          = 1116,
    PMSG_PEER_SUBSCRIBE_REPLY           = 1117,
    PMSG_PEER_UNSUBSCRIBE_REPLY         = 1118,
    PMSG_GET_STATE_REPLY                = 1119,
    PMSG_IS_AFFILIATE_REPLY             = 1120,
    PMSG_QUERY_AFFILIATES_REPLY         = 1121,
    PMSG_FIND_USER_REPLY                = 1122,
    PMSG_CHECK_TITLE_MESSAGES_REPLY     = 1123,
    PMSG_TEAM_LIST_USER_TEAMS_REPLY     = 1124,
    PMSG_LOGON_CHECK_REPLY              = 1125,
    PMSG_FIND_USERS_REPLY               = 1126,
    PMSG_PEER_SUBSCRIBE_EX_REPLY        = 1127,
    PMSG_PURGE_USER_REPLY               = 1128,
    PMSG_GET_FRIENDS_LIST_REPLY         = 1129,
    PMSG_CONNECTION_HEALTH_REPLY        = 1130,
    PMSG_MAX_REPLY_TYPE                 = 1130
};

#define P_STATE_MASK_NONE           0x0000
#define P_STATE_MASK_ONLINE         0x0001 // Set if online
#define P_STATE_MASK_PLAYING        0x0002 // Set if playing a game
#define P_STATE_MASK_CLOAKED        0x0004 // Set to fake being offline
#define P_STATE_MASK_VOICE          0x0008 // Set if supports voice
#define P_STATE_MASK_JOINABLE       0x0010 // Set if session is joinable
#define P_STATE_MASK_GUESTS         0x0060
#define P_STATE_MASK_RESERVED0      0x0080
#define P_STATE_MASK_JOINABLE_FRIENDS_ONLY 0x00000100
#define P_STATE_MASK_PARTY_JOINABLE 0x00000200
#define P_STATE_MASK_PARTY_JOINABLE_FRIENDS_ONLY 0x00000400
#define P_STATE_MASK_PARTY_PLAYING               0x00000800

#define P_STATE_MASK_CONSOLE_TYPE   0x00007000
#define P_STATE_ENUM_CONSOLE_XBOX   0x00000000
#define P_STATE_ENUM_CONSOLE_XENON  0x00001000
#define P_STATE_ENUM_CONSOLE_WINPC  0x00002000
#define P_STATE_ENUM_CONSOLE_RSVD1  0x00003000
#define P_STATE_ENUM_CONSOLE_RSVD2  0x00004000
#define P_STATE_ENUM_CONSOLE_RSVD3  0x00005000
#define P_STATE_ENUM_CONSOLE_RSVD4  0x00006000
#define P_STATE_ENUM_CONSOLE_RSVD5  0x00007000

#define P_STATE_ENUM_ONLINE         0x00000000
#define P_STATE_ENUM_AWAY           0x00010000
#define P_STATE_ENUM_BUSY           0x00020000
#define P_STATE_ENUM_WEB            0x00030000
#define P_STATE_MASK_USER_STATE     0x000F0000

#define P_STATE_MASK_PARTY_COUNTER  0x00300000

// reuse of client flags for server-specific flags
#define P_STATE_MASK_CLIENTFLAGS 0xFC000000
#define P_STATE_MASK_TITLEID_CHANGED 0x80000000
#define P_STATE_MASK_TITLEDATA_CHANGED 0x40000000
#define P_STATE_MASK_SESSIONID_CHANGED 0x20000000
#define P_STATE_MASK_RICHPRES_CHANGED 0x10000000

// notification filters
#define P_STATE_MASK_NOTIFY_XBOX (~P_STATE_MASK_RICHPRES_CHANGED)
#define P_STATE_MASK_NOTIFY_XENON_PEER (~P_STATE_MASK_TITLEDATA_CHANGED)
// #define P_STATE_MASK_NOTIFY_XENON_FRIEND (this is now variable, via config setting)

#define P_STATE_MASK_SENTREQUEST     0x40000000
#define P_STATE_MASK_RECEIVEDREQUEST 0x80000000

#define P_BUDDY_STATUS_OK      0 // Mutualy accepted buddy
#define P_BUDDY_STATUS_PENDING 1 // Buddy request pending accetance
#define P_BUDDY_STATUS_REQUEST 2 // Buddy request to accept or reject

// affiliates
// actual affiliate lists
#define X_AFFILIATE_ENCOUNTERED_INDEX 0
#define X_AFFILIATE_COMPLETED_GAME_INDEX 1
#define X_AFFILIATE_POSITIVE_FEEDBACK_INDEX 2
#define X_AFFILIATE_NEGATIVE_FEEDBACK_INDEX 3
#define X_AFFILIATE_AVOIDING_ME_INDEX 4
#define X_AFFILIATE_FAVORITES_INDEX 5

#define NUM_STORED_AFFILIATE_LISTS 6

// emulated lists
#define X_AFFILIATE_FRIEND_INDEX 16
#define X_AFFILIATE_BLOCK_INDEX 17
#define X_AFFILIATE_MUTE_INDEX 18

#define X_AFFILIATE_INDEX_ERROR 0xFFFFFFFF

#define X_AFFILIATE_FLAGS_IN_USE 0x0007003F

#define X_ADD_AFFILIATE_MAX 16

#define X_AFFILIATE_INDEX_TO_FLAG(dwIndex) (1 << dwIndex)
#define X_AFFILIATE_FLAG_TO_INDEX(dwFlag) (\
    ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(X_AFFILIATE_ENCOUNTERED_INDEX)) ? X_AFFILIATE_ENCOUNTERED_INDEX : \
    ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(X_AFFILIATE_COMPLETED_GAME_INDEX)) ? X_AFFILIATE_COMPLETED_GAME_INDEX : \
    ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(X_AFFILIATE_POSITIVE_FEEDBACK_INDEX)) ? X_AFFILIATE_POSITIVE_FEEDBACK_INDEX : \
    ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(X_AFFILIATE_NEGATIVE_FEEDBACK_INDEX)) ? X_AFFILIATE_NEGATIVE_FEEDBACK_INDEX : \
    ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(X_AFFILIATE_AVOIDING_ME_INDEX)) ? X_AFFILIATE_AVOIDING_ME_INDEX : \
    ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(X_AFFILIATE_FAVORITES_INDEX)) ? X_AFFILIATE_FAVORITES_INDEX : \
    ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(X_AFFILIATE_FRIEND_INDEX)) ? X_AFFILIATE_FRIEND_INDEX : \
    ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(X_AFFILIATE_BLOCK_INDEX)) ? X_AFFILIATE_BLOCK_INDEX : \
    ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(X_AFFILIATE_MUTE_INDEX)) ? X_AFFILIATE_MUTE_INDEX : X_AFFILIATE_INDEX_ERROR)

#define X_PEER_SUBSCRIBE_EX_USER_FLAGS_MASK       0xFF00000000000000
#define X_PEER_SUBSCRIBE_EX_USER_FLAGS_ADD        0x0100000000000000
#define X_PEER_SUBSCRIBE_EX_USER_FLAGS_REMOVE     0x0200000000000000
#define X_PEER_SUBSCRIBE_EX_FLAGS_USE_DIFFS       0x1

// Used by all Presence and Notification protocols that accept an answer member
enum P_INVITE_REPLIES
{
    PINVITE_REPLY_NO    = 0,
    PINVITE_REPLY_YES   = 1,
    PINVITE_REPLY_NEVER = 2,
};

enum P_QUEUE_TYPES
{
    //
    // Outgoing queued response items
    //
    PQUEUE_BUDDY_REQ     = 0,
    PQUEUE_LIST_CHANGE   = 1,
    PQUEUE_PRESENCE      = 2,
    PQUEUE_INVITE        = 3,
    PQUEUE_INVITE_ANSWER = 4,
    PQUEUE_TRANSIENT_MSGS= 5,
    PQUEUE_PEER_PRESENCE = 6,
    PQUEUE_PRESENCE_2    = 7,

    PQUEUE_NUM_TYPES     = 8
};

#define QFLAG_MASK(QType)   ( 1 << (QType))

enum P_LIST_OPERATIONS
{
    PLIST_BUDDY_NOP     = 0,
    PLIST_BUDDY_ADD     = 1,
    PLIST_BUDDY_ADDED   = 2,
    PLIST_BUDDY_ACCEPT  = 3,
    PLIST_BUDDY_REJECT  = 4,
    PLIST_BUDDY_DELETE  = 5
};

#define IGNOREME_SESSID     0
#define MSGTYPE_ACK         0xffffffff

//
// Current version is v1.00
//
#define CURRENT_XQPROTOCOL_VER 0x00010000

//
// Various protocol related constants
//
#define MIN_QMSG_SIZE               4
#define MAX_QMSG_SIZE               0x10000 //~64k
#define MAX_HELLO_DESCRIPTION_LEN   80

enum Q_MSG_TYPES
{
    //
    // Incoming messages
    //
    QMSG_MIN_REQ_TYPE                   =  0,
    QMSG_HELLO                          =  0,
    QMSG_USER_INFO                      =  1,
    QMSG_ADD                            =  2,
    QMSG_DELETE                         =  3,
    QMSG_DELETE_MATCHES                 =  4,
    QMSG_DEAD_XBOX                      =  5,
    QMSG_DEAD_SG                        =  6,
    QMSG_LIST                           =  7,
    QMSG_DEQUEUE                        =  8,
    QMSG_DEAD_USER                      =  9,
    QMSG_WEB_USER_INFO                  = 10,
    QMSG_WEB_PRESENCE                   = 11,
    QMSG_WEB_LIST                       = 12,
    QMSG_ENUM_MESSAGES                  = 13,
    QMSG_MESSAGE_SUMMARY                = 14,
    QMSG_MESSAGE_DETAILS                = 15,
    QMSG_DELETE_MESSAGE                 = 16,
    QMSG_SEND_MESSAGE                   = 17,
    QMSG_REVOKE_MESSAGE                 = 18,
    QMSG_DELETE_TITLE                   = 19,
    QMSG_ENUM_TITLES                    = 20,
    QMSG_MESSAGE_FLAGS                  = 21,
    QMSG_ENUM_SYSTEM_MESSAGES           = 22,
    QMSG_SYSTEM_MESSAGE_DETAILS         = 23,
    QMSG_DELETE_SYSTEM_MESSAGE          = 24,
    QMSG_SEND_SYSTEM_MESSAGE            = 25,
    QMSG_REVOKE_MESSAGE_EX              = 26,
    QMSG_ENUM_MESSAGES_2                = 27,
    QMSG_MESSAGE_SUMMARY_2              = 28,
    QMSG_MAX_REQ_TYPE                   = 28,

    //
    // Outgoing messages
    //
    QMSG_MIN_REPLY_TYPE                 = 100,
    QMSG_LIST_REPLY                     = 100,
    QMSG_WEB_LIST_REPLY                 = 101,
    QMSG_ENUM_MESSAGES_REPLY            = 102,
    QMSG_MESSAGE_SUMMARY_REPLY          = 103,
    QMSG_MESSAGE_DETAILS_REPLY          = 104,
    QMSG_DELETE_MESSAGE_REPLY           = 105,
    QMSG_SEND_MESSAGE_REPLY             = 106,
    QMSG_REVOKE_MESSAGE_REPLY           = 107,
    QMSG_DELETE_TITLE_REPLY             = 108,
    QMSG_ENUM_TITLES_REPLY              = 109,
    QMSG_MESSAGE_FLAGS_REPLY            = 110,
    QMSG_ENUM_SYSTEM_MESSAGES_REPLY = 111,
    QMSG_SYSTEM_MESSAGE_DETAILS_REPLY = 112,
    QMSG_DELETE_SYSTEM_MESSAGE_REPLY = 113,
    QMSG_SEND_SYSTEM_MESSAGE_REPLY      = 114,
    QMSG_ENUM_MESSAGES_2_REPLY          = 115,
    QMSG_MESSAGE_SUMMARY_2_REPLY        = 116,
    QMSG_LIST_REPLY_2                   = 117,
    QMSG_MAX_REPLY_TYPE                 = 117
};
//----------------------------------------------------------------------------+
//  Structures
//

#ifdef __cplusplus

#pragma pack(push, 1)

// connection/notificaiton server data protocol

namespace XONLINE_SUBNOTI
{
    // Schema identifier for data objects.
    enum DATA_TYPES
    {
        eMinType = 1000,

        eFriendsList = 1000,
        eBasicPresence = 1001,
        eExtendedPresence = 1002,
        eRichPresenceString = 1003,
        eBasicProfile = 1004,
        eExtendedProfile = 1005,
        eAvatar = 1006,
        ePartyInfo = 1007,

        eMaxType = 1007
    };

    // substructure used to identify data objects for subscription, query, etc.
    struct DATA_OBJECT_SPECIFIER
    {
        // Schema version identifier.
        WORD wObjectSize;

        // schema identifier.  see DATA_TYPES.
        WORD wDataType;

        // optional subtype for data.  e.g. TitleID for data specific to a title.  Zero if unused.
        DWORD dwDataSubType;

        // User who owns the data
        ULONGLONG qwOwnerXUID;
    };

    // header for all data types in the subscription/notification system.
    struct BASE_DATA_HEADER
    {
        // object specifier info.
        DATA_OBJECT_SPECIFIER doSpec;

        // Extra flags for this piece of data.
        DWORD dwHeaderFlags;
    };

// data header flags.
#define XONLINE_CONNSRV_DATA_FLAG_SHARE_EVERYONE 0x1
#define XONLINE_CONNSRV_DATA_FLAG_SHARE_FRIENDS 0x2
#define XONLINE_CONNSRV_DATA_FLAG_LANGUAGE_SPECIFIC 0x4

    // Schema definition for DATA_TYPES.eFriendsList, etc.
    struct USER_LIST_DATA :
        public BASE_DATA_HEADER
    {
        // list version.
        DWORD dwListVersion;

        // Count of users.
        DWORD dwNumUsers;

        // the list of users.
        // USER_DATA rgUsers[dwNumUsers];
    };

    // substructure for USER_LIST_DATA representing a single User.
    struct USER_DATA
    {
        // The XUID of the user.
        ULONGLONG qwXUID;

        // Extra flags for this user.
        DWORD dwUserFlags;
    };

// user list data flags
#define XONLINE_CONNSRV_USER_LIST_MASK_FRIEND_STATUS 0x3
#define XONLINE_CONNSRV_USER_LIST_SHIFT_FRIEND_STATUS 0

    // Schema definition for DATA_TYPES.eBasicPresence
    struct BASIC_PRESENCE_DATA :
        public BASE_DATA_HEADER
    {
        // The gamertag of the user.
        char szGamertag[XONLINE_GAMERTAG_SIZE];

        // The title the user is playing.
        DWORD dwTitleID;

        // Last seen time for this user.
        DWORD mtLastSeen;

        // SessionID for the user.
        ULONGLONG qwSessionID;

        // Basic presence state.
        DWORD dwState;
    };
}

//
// This is the basic message framing structure from which the queue and presence
// server protocols are derived.
//
// dwMsgType is an enumerated value unique across protocols
// dwMsgLen is the amount of message data that follows this header
// dwSeqNum is a client-assigned sequence number used to resolve async races
// dwSessID is a connection server assigned session ID used to resolve async races
//
struct BASE_MSG_HEADER
{
    DWORD dwMsgType;
    DWORD dwMsgLen;
    DWORD dwSeqNum;
    SGADDR sgaddr;

    // BYTE rgbMsgData[ dwMsgLen ];
};

//
// This is the basic acknowledgement message used in all derived protocols to
// signal reception of certain messages and indicate their resulting status.
//
struct BASE_ACK_MSG : public BASE_MSG_HEADER
{
    DWORD dwAckMsgType;     // dwMsgType of message being acknowledged
    DWORD dwAckSeqNum;      // dwSeqNum of message being acknowledged
    ULONGLONG qwAckUserID;
    HRESULT hrAck;
};

//
// Web Friends basic structure
//
struct PQ_WEB_FRIEND
{
    ULONGLONG qwUserID;
    DWORD dwState;
    DWORD dwTitleID;
    WORD cbTitleStuff;
    // byte rgbTitleStuff[];            // Binary
};

//
// This must be the first message sent to the server after establishing
// a TCP connection
//
struct Q_HELLO_MSG : public BASE_MSG_HEADER
{
    DWORD dwProtocolVersion;    // Hi word | lo word

    // char szDescription[];    // NULL-terminated ASCII string
};

//
// Before sending any messages pertaining to a user, this message must be
// sent to the server to establish the user's queues.
//
struct Q_USER_INFO_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
    DWORD dwAltTitleID1;
    DWORD dwAltTitleID2;
    DWORD dwAltTitleID3;
    DWORD dwAltTitleID4;
    WORD wBlockCount;
    // ULONGLONG qwBlockedUsers[ wBlockCount ];
};

//
// Add a new item asynchronously to one or more users' Qs, given the item type
//
struct Q_ADD_MSG : public BASE_MSG_HEADER
{
    WORD wQType;
    WORD wUserCount;

    // ULONGLONG qwUserIDs[ dwUserCount ];
    // BYTE rgbData[];
};

//
// Delete an item or range of items of the given item type from a user's Q
//
struct Q_DELETE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    WORD wQType;
    DWORD dwFirstItemID;
    DWORD dwLastItemID;      // Set == dwFirstItemID to delete one item
};

//
// Delete any matching items of the given item type from one or more users' Qs
//
struct Q_DELETE_MATCHES_MSG : public BASE_MSG_HEADER
{
    WORD wQType;
    WORD wMatchAttrNum;   // must be zero for now
    WORD wUserCount;

    // ULONGLONG qwUserIDs[ dwUserCount ];
    // BYTE rgbMatchData[ MatchAttrLen ];
};

//
// Inform the Q server that the given user just went offline.
//
struct Q_DEAD_USER_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
};

//
// Inform the Q server that the given XBox just went offline, so any
// items pertaining to this address that are no longer relevant should be
// deleted.
//
struct Q_DEAD_XBOX_MSG : public BASE_MSG_HEADER
{
};

//
// Inform the Q server that the given SG just went offline, so any users
// who were on this SG should be considered offline also.  This will end
// up emptying many Q's, as well as potentially deleting many individual items.
//
struct Q_DEAD_SG_MSG : public BASE_MSG_HEADER
{
};

//
// Ask the Q server to send a Q_LIST_REPLY_MSG containing up to the number of
// items given of a particular type for a certain user.
//
struct Q_LIST_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    WORD  wQType;
    DWORD dwStartItemID;
    WORD  wMaxItems;
    DWORD dwMaxTotalItemDataSize;
};

//
// Ask the Q server to send a Q_LIST_REPLY_MSG containing up to the number of
// items given of a particular type for a certain user.  The items returned
// are removed from the queue.
//
struct Q_DEQUEUE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    WORD  wQType;
    DWORD dwStartItemID;
    WORD  wMaxItems;
    DWORD dwMaxTotalItemDataSize;
};

//
// Register a Web user with the Q Server
//
struct Q_WEB_USER_INFO_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    // ULONGLONG rgqwFriendIDs[];
};

//
// Send the Q server updated presence information for a Web user
//
struct Q_WEB_PRESENCE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwFriendID;
    DWORD dwFriendState;
    DWORD dwFriendTitleID;
    WORD cbTitleStuff;
    // byte rgbTitleStuff[];            // Binary
};

//
// Ask the Q server to send a Q_WEB_LIST_REPLY_MSG containing the presence information
// for all online friends.
//
struct Q_WEB_LIST_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
};

//
// The asynchronous reply to a Q_LIST_MSG or Q_DEQUEUE_MSG
//
struct Q_LIST_REPLY_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    WORD  wQType;
    HRESULT hr;
    DWORD dwNextItemID;
    WORD  wQLeft;
    WORD  wNumItems;
    DWORD dwTotalItemDataSize;
    DWORD cdwQVals;

    // CQVal rgdwQVals[ cdwQVals ];
    // Q_LIST_ITEM rgItems[ wNumItems ];
};

//
// The asynchronous reply to a Q_LIST_MSG or Q_DEQUEUE_MSG
//
struct Q_LIST_REPLY_2_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    WORD  wQType;
    HRESULT hr;
    DWORD dwNextItemID;
    WORD  wQLeft;
    WORD  wNumItems;
    DWORD dwTotalItemDataSize;
    DWORD cdwQVals;
    BYTE szLocale[XONLINE_PRESENCE_LOCALE_SIZE];

    // CQVal rgdwQVals[ cdwQVals ];
    // Q_LIST_ITEM rgItems[ wNumItems ];
};

struct Q_LIST_ITEM
{
    DWORD dwItemID;
    WORD wItemLen;

    // BYTE rgbItemData[dwItemLen];
};

//
// The asynchronous reply to a Q_WEB_LIST
//
struct Q_WEB_LIST_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    WORD  wNumItems;

    // PQ_WEB_FRIEND rgFriends[ wNumItems ];
};

// Protocol structures for Messaging
struct Q_ENUM_MESSAGES_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID; // XPNFD requires that UserID be the first member
};

struct Q_MESSAGE_SUMMARY
{
    ULONGLONG qwSenderID;
    ULONGLONG qwSenderContext;
    MSGTIME mtSentTime;
    DWORD dwMessageID;
    DWORD dwMessageFlags;
    DWORD dwSenderTitleID;
    WORD wExpireMinutes; // An offset in minutes from the sent time
    WORD cbDetails;
    BYTE bMessageType;
    char szSenderName[XONLINE_GAMERTAG_SIZE-1];
};

struct Q_ENUM_MESSAGES_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    WORD cMessages;
    // Q_MESSAGE_SUMMARY rgMessages[];
};

struct Q_MESSAGE_SUMMARY_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID; // XPNFD requires that UserID be the first member
    DWORD dwMessageID;
};

struct Q_MESSAGE_SUMMARY_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    Q_MESSAGE_SUMMARY summary;
};

struct Q_ENUM_MESSAGES_2_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID; // XPNFD requires that UserID be the first member
};

struct Q_MESSAGE_SUMMARY_2
{
    ULONGLONG qwSenderID;
    ULONGLONG qwSenderContext;
    MSGTIME mtSentTime;
    DWORD dwMessageID;
    DWORD dwMessageFlags;
    DWORD dwSenderTitleID;
    WORD wExpireMinutes; // An offset in minutes from the sent time
    WORD cbDetails;
    BYTE bMessageType;
    CHAR szSenderName[XONLINE_GAMERTAG_SIZE-1];
    WCHAR szSubject[XONLINE_MAX_SUBJECT_SIZE]; // Subject line - unicode
};

struct Q_ENUM_MESSAGES_2_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    WORD cMessages;
    // Q_MESSAGE_SUMMARY_2 rgMessages[];
};

struct Q_MESSAGE_SUMMARY_2_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID; // XPNFD requires that UserID be the first member
    DWORD dwMessageID;
};

struct Q_MESSAGE_SUMMARY_2_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    Q_MESSAGE_SUMMARY_2 summary;
};

struct Q_MESSAGE_DETAILS_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID; // XPNFD requires that UserID be the first member
    DWORD dwMessageID;
    DWORD dwSetFlags;
    DWORD dwUnsetFlags;
};

struct Q_MESSAGE_DETAILS_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    Q_MESSAGE_SUMMARY summary;
    // BYTE pbDetails[];
};

#define XMSG_DELETE_MESSAGE_FLAG_BLOCK_SENDER 0x00000001

struct Q_DELETE_MESSAGE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID; // XPNFD requires that UserID be the first member
    DWORD dwMessageID;
    DWORD dwFlags;
};

struct Q_DELETE_MESSAGE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

struct Q_SEND_MESSAGE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwSenderID; // XPNFD requires that UserID be the first member
    ULONGLONG qwSenderContext;
    DWORD dwMessageFlags;
    DWORD dwSenderTitleID;
    WORD wExpireMinutes;
    WORD cbDetails;
    WORD cRecipients;
    BYTE bMessageType;
    char szSenderName[XONLINE_GAMERTAG_SIZE-1];

    // ULONGLONG qwRecipientIDs[];
    // BYTE pbDetails[];
};

//
// Invite Messages between Presence & Notification clusters include the following information
//  tacked on to the end of a Q_SEND_MESSAGE_MSG, one per recipient.
//
struct Q_SEND_MESSAGE_ADDENDUM
{
    BYTE        fFriend;
    ULONGLONG   qwWebID;
};

struct Q_RECIPIENT_RESULT
{
    ULONGLONG qwUserID;
    union // If the send failed, this is the error code, if it succeeded this is the message ID
    {
        DWORD dwMessageID;
        HRESULT hrRecipient;
    };
};

struct Q_SEND_MESSAGE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    WORD cRecipients;
    // Q_RECIPIENT_RESULT recipients[];
};

struct Q_SEND_MESSAGE_INTERNAL_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    DWORD dwContext;
    WORD cRecipients;
    // Q_RECIPIENT_RESULT recipients[];
};

// This has been superseded by Q_REVOKE_MESSAGE_EX_MSG, but must be kept for
// compatibility with the December 2003 XDK.
struct Q_REVOKE_MESSAGE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwSenderID; // XPNFD requires that UserID be the first member
    ULONGLONG qwSenderContext; // Never used, must be zero
    WORD cRecipients;
    BYTE bMessageType; // Never used, must be zero
    // Q_RECIPIENT_RESULT recipients[];
};

#define XMSG_REVOKE_MESSAGE_EX_FLAG_BLOCK_SENDER 0x00000001
#define XMSG_REVOKE_MESSAGE_EX_FLAG_USE_ID       0x00000002
#define XMSG_REVOKE_MESSAGE_EX_FLAG_USE_SENDER   0x00000004
#define XMSG_REVOKE_MESSAGE_EX_FLAG_USE_CONTEXT  0x00000008
#define XMSG_REVOKE_MESSAGE_EX_FLAG_USE_PROP     0x00000010
#define XMSG_REVOKE_MESSAGE_EX_FLAG_USE_TYPE     0x00000020
#define XMSG_REVOKE_MESSAGE_EX_FLAGS_RESERVED    0xFFFFFFC0

struct Q_REVOKE_MESSAGE_EX_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwSenderID; // XPNFD requires that UserID be the first member
    ULONGLONG qwSenderContext;
    DWORD dwFlags;
    WORD wPropTag;
    WORD cRecipients;
    WORD cbProp;
    BYTE bMessageType;
    // Q_RECIPIENT_RESULT rgRecipients[ cRecipients ];
    // BYTE rgbProp[ cbProp ];
};

// Common reply structure shared by Revoke and RevokeEx
struct Q_REVOKE_MESSAGE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

struct Q_DELETE_TITLE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID; // XPNFD requires that UserID be the first member
    DWORD dwTitleID;
};

struct Q_DELETE_TITLE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

struct Q_ENUM_TITLES_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID; // XPNFD requires that UserID be the first member
};

#define USER_TITLE_FLAG_ACCEPT_MARKETING 0x00000001 // The user has opted in to marketing for this title

struct Q_USER_TITLE
{
    DWORD dwTitleID;
    FILETIME ftLastLogon;
    DWORD dwFlags;
};

struct Q_ENUM_TITLES_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    WORD cTitles;
    // Q_USER_TITLE rgTitles[cTitles];
};

struct Q_MESSAGE_FLAGS_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID; // XPNFD requires that UserID be the first member
    DWORD dwMessageID;
    DWORD dwSetFlags;
    DWORD dwUnsetFlags;
};

struct Q_MESSAGE_FLAGS_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

//
// System message support (includes system, title, region messages)
//

struct Q_ENUM_SYSTEM_MESSAGES_MSG : public BASE_MSG_HEADER
{
    DWORD dwTitleID; // XPNFD requires that TitleID be the first member for system messages
};

#define XMSG_SYSTEM_MESSAGE_DESCRIPTION_LEN 64

struct Q_SYSTEM_MESSAGE_SUMMARY
{
    DWORD dwTitleID; // XPNFD requires that TitleID be the first member for system messages

    ULONGLONG qwSenderContext;
    FILETIME ftSentTime;
    DWORD dwRegion;
    DWORD dwMessageID;
    DWORD dwMessageFlags;
    WORD wExpireMinutes; // An offset in minutes from the sent time
    WORD cbDetails;
    BYTE bMessageType;
    char szSenderName[XONLINE_GAMERTAG_SIZE-1];
    char szDescription[XMSG_SYSTEM_MESSAGE_DESCRIPTION_LEN];
};

struct Q_ENUM_SYSTEM_MESSAGES_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    WORD cMessages;
    // Q_SYSTEM_MESSAGE_SUMMARY rgMessages[cMessages];
};

struct Q_SYSTEM_MESSAGE_DETAILS_MSG : public BASE_MSG_HEADER
{
    DWORD dwTitleID; // XPNFD requires that TitleID be the first member for system messages
    DWORD dwMessageID;
};

struct Q_SYSTEM_MESSAGE_DETAILS_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    Q_SYSTEM_MESSAGE_SUMMARY summary;
    // BYTE pbDetails[summary.cbDetails];
};

#define XMSG_DELETE_SYSTEM_MESSAGE_FLAG_REVOKE_ALL  0x00000001

struct Q_DELETE_SYSTEM_MESSAGE_MSG : public BASE_MSG_HEADER
{
    DWORD dwTitleID; // XPNFD requires that TitleID be the first member for system messages
    DWORD dwMessageID;
    DWORD dwFlags;
};

struct Q_DELETE_SYSTEM_MESSAGE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

struct Q_SEND_SYSTEM_MESSAGE_MSG : public BASE_MSG_HEADER
{
    DWORD dwTitleID; // XPNFD requires that TitleID be the first member for system messages
    ULONGLONG qwSenderContext;
    FILETIME ftSentTime;
    DWORD dwRegion;
    DWORD dwMessageFlags;
    WORD wExpireMinutes;
    WORD cbDetails;
    BYTE bMessageType;
    char szSenderName[XONLINE_GAMERTAG_SIZE-1];
    char szDescription[XMSG_SYSTEM_MESSAGE_DESCRIPTION_LEN];
    // BYTE pbDetails[cbDetails];
};

struct Q_SEND_SYSTEM_MESSAGE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    DWORD dwMessageID;
};


// End messaging structures

//
// This must be the first message sent to the server after establishing
// a TCP connection
//
struct P_HELLO_MSG : public BASE_MSG_HEADER
{
    DWORD dwProtocolVersion;    // Hi word | lo word
    // char szDescription[];    // NULL-terminated ASCII string
};

//
// This checks to see if the user is already logged on in a different location.
//
struct P_LOGON_CHECK_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
};

//
// this is the reply type for P_LOGON_CHECK_MSG.
//
struct P_LOGON_CHECK_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

//
// This establishes the user's presence in the system
//
struct P_ALIVE_MSG : public BASE_MSG_HEADER
{
    // User Info
    ULONGLONG qwUserID;
    DWORD dwTitleID;
    WORD  cbAcctName;
    // Sync info
    DWORD dwBuddyListVersion;
    DWORD dwBlockListVersion;
    // State into
    DWORD dwState;
    ULONGLONG qwMatchSessionID;
    WORD  cbNickname;
    WORD  cbTitleStuff;
    // char szAcctName[];               // ASCII Null terminated
    // byte rgbTitleStuff[];            // Binary
    // byte rgbNickName[];              // Binary
};

struct P_ALIVE_2_MSG : public BASE_MSG_HEADER
{
    // User Info
    ULONGLONG            qwUserID;                  // User Id
    WORD                 cbAcctName;                // Size of szAcctName

    // Peer Session
    XNADDR xnaddr;
    XNKID xnkid;
    XNKEY xnkey;

    // Sync info
    DWORD                dwBuddyListVersion;        // Client Friend list version
    DWORD                dwBlockListVersion;        // Client Mute list version

    // Auth info
    XBOX_LIBRARY_VERSION clientVersion;             // Client library version
    DWORD                dwTitleID;                 // Title Id
    DWORD                dwTitleVersion;            // Title version
    DWORD                dwTitleRegion;             // Title region
    WORD                 ipportI;                   // IP port of the client on the Internet
    IN_ADDR              ipaI;                      // IP address of the client on the Internet
    LARGE_INTEGER        liNonce;                   // A random nonce associated with this session
    LARGE_INTEGER        liTimeInit;                // FILETIME marking session initiation with SG

    // char szAcctName[];               // ASCII Null terminated
};

struct P_ALIVE_INTERNAL_MSG : public BASE_MSG_HEADER
{
    // User Info
    ULONGLONG             qwUserID;                  // User Id
    WORD                  cbAcctName;                // Size of szAcctName

    // Peer Session
    XNADDR xnaddr;
    XNKID xnkid;
    XNKEY xnkey;

    // Sync info
    DWORD                 dwBuddyListVersion;       // Client Friend list version
    DWORD                 dwBlockListVersion;       // Client Mute list version

    // Auth info
    XBOX_LIBRARY_VERSION  clientVersion;            // Client library version
    DWORD                 dwAuthDataFlags;          // Auth Flags
    DWORD                 dwTitleID;                // Title Id
    DWORD                 dwAltTitleID1;            // Alt Title Id1
    DWORD                 dwAltTitleID2;            // Alt Title Id2
    DWORD                 dwAltTitleID3;            // Alt Title Id3
    DWORD                 dwAltTitleID4;            // Alt Title Id4
    DWORD                 dwTitleVersion;           // Title version
    DWORD                 dwTitleRegion;            // Title region
    WORD                  ipportI;                  // IP port of the client on the Internet
    IN_ADDR               ipaI;                     // IP address of the client on the Internet
    LARGE_INTEGER         liNonce;                  // A random nonce associated with this session
    LARGE_INTEGER         liTimeInit;               // FILETIME marking session initiation with SG

    // char szAcctName[];               // ASCII Null terminated
};

struct P_ALIVE_INTERNAL_2_MSG : public BASE_MSG_HEADER
{
    // User Info
    ULONGLONG             qwUserID;                  // User Id
    WORD                  cbAcctName;                // Size of szAcctName

    // Peer Session
    XNADDR xnaddr;
    XNKID xnkid;
    XNKEY xnkey;

    // Sync info
    DWORD                 dwBuddyListVersion;       // Client Friend list version
    DWORD                 dwBlockListVersion;       // Client Mute list version

    // Auth info
    XBOX_LIBRARY_VERSION  clientVersion;            // Client library version
    DWORD                 dwAuthDataFlags;          // Auth Flags
    DWORD                 dwTitleID;                // Title Id
    DWORD                 dwAltTitleID1;            // Alt Title Id1
    DWORD                 dwAltTitleID2;            // Alt Title Id2
    DWORD                 dwAltTitleID3;            // Alt Title Id3
    DWORD                 dwAltTitleID4;            // Alt Title Id4
    DWORD                 dwTitleVersion;           // Title version
    DWORD                 dwTitleRegion;            // Title region
    WORD                  ipportI;                  // IP port of the client on the Internet
    IN_ADDR               ipaI;                     // IP address of the client on the Internet
    LARGE_INTEGER         liNonce;                  // A random nonce associated with this session
    LARGE_INTEGER         liTimeInit;               // FILETIME marking session initiation with SG
    BYTE                  szLocale[XONLINE_PRESENCE_LOCALE_SIZE]; // cached user's locale for use in localizing strings

    ULONGLONG             qwVersionFlags;

    // char szAcctName[];               // ASCII Null terminated
};

#define XONLINE_PRESENCE_VERSION_FLAGS_USE_CONNECTION_SERVER 0x0001000000000000

//
// The asynchronous reply to a P_ALIVE_MSG is contained in one of these
//
struct P_REPLY_BUDDY
{
    ULONGLONG qwBuddyID;
    WORD  cbAcctName;                   // Includes the '\0'
    BYTE  bStatus;
    // char szAcctName;                 // ASCII Null terminated
};

struct P_REPLY_BLOCK
{
    ULONGLONG qwBlockID;
};

struct P_ALIVE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;                         // On fail other fields set to 0
    DWORD dwBuddyListVersion;
    WORD  cBuddiesSent;
    DWORD dwBlockListVersion;
    WORD  cBlocksSent;
    // P_REPLY_BUDDY rgBuddies[]
    // P_REPLY_BLOCK rgBlocks[]
};

//
// Check for system messages on a title change
//
struct P_CHECK_TITLE_MESSAGES_MSG : public BASE_MSG_HEADER
{
    ULONGLONG             qwUserID;                 // User Id
    DWORD                 dwTitleID;                // Title Id
    DWORD                 dwAltTitleID1;            // Alt Title Id1
    DWORD                 dwAltTitleID2;            // Alt Title Id2
    DWORD                 dwAltTitleID3;            // Alt Title Id3
    DWORD                 dwAltTitleID4;            // Alt Title Id4
    DWORD                 dwTitleVersion;           // Title version
    DWORD                 dwTitleRegion;            // Title region
};

struct P_CHECK_TITLE_MESSAGES_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

//
// Resync the buddy and block lists
//
struct P_SYNC_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwBuddyListVersion;
    DWORD dwBlockListVersion;
};

//
// The asynchronous reply to a P_SYNC_MSG is contained in one of these
//
struct P_SYNC_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;                         // On fail other fields set to 0
    DWORD dwBuddyListVersion;
    WORD  cBuddiesSent;
    DWORD dwBlockListVersion;
    WORD  cBlocksSent;
    // P_REPLY_BUDDY rgBuddies[]
    // P_REPLY_BLOCK rgBlocks[]
};

//
// Refresh the presence and invitation notification queues
//
struct P_REFRESH_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
};

//
// Attempt to add the given person to the sender's buddy list, either by the
// person's ID or name.
//
struct P_ADD_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwSenderID;
    ULONGLONG qwBuddyID;
    WORD  cbBuddyAcctname;
    // char szBuddyAcctName[ cbBuddyAcctname];   // ASCII Null terminated
                                                 // only used if qwBuddyID == 0
};

//
// Attempt to add the given person to the sender's buddy list, either by the
// person's ID or name.  Includes a message.
//
struct P_ADD_2_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwSenderID;
    ULONGLONG qwBuddyID;
    DWORD dwMessageFlags;
    WORD cbDetails;
    char szBuddyAcctName[ XONLINE_GAMERTAG_SIZE ]; // ASCII Null terminated
                                                   // only used if qwBuddyID == 0
    // BYTE pbDetails[cbDetails];
};

//
// Attempt to add the given users to the sender's affiliate list.
// Includes flags describing the type of affiliation.
//
struct P_ADD_AFFILIATES_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwSenderID;
    DWORD dwListFlag;
    DWORD dwTitleID;
    WORD cwAffiliates;
    // ULONGLONG pqwAfilliateIDs[cwAffiliates];
};

//
// query if a user is on the sender's affiliates lists.
//
struct P_IS_AFFILIATE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwSenderID;
    ULONGLONG qwAffiliateID;
};

//
// query if a user is on the sender's affiliates lists.
//
struct P_IS_AFFILIATE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    ULONGLONG qwAffiliateID;
    DWORD dwListFlags;
};

//
// query the sender's affiliates lists.
//
struct P_QUERY_AFFILIATES_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwSenderID;
    DWORD dwListFlags;
    DWORD cdwLimit;
    DWORD dwOnlineTitleID;
};

//
// query if a user is on the sender's affiliates lists.
//
struct P_QUERY_AFFILIATES_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    DWORD cdwResults;

    // P_QUERY_AFFILIATES_REPLY_DATA_MSG rgResults[cdwResults];
};

//
// query if a user is on the sender's affiliates lists.
//
struct P_QUERY_AFFILIATES_REPLY_DATA_MSG
{
    ULONGLONG qwAffiliateID;
    DWORD dwListFlags;
    DWORD dwTitleID;
    ULONGLONG qwSessionID;
    MSGTIME mtDateUpdated;
    char szGamerTag[XONLINE_GAMERTAG_SIZE];
};


//
// internal message to migrate a user to another xpserver
//
struct P_USER_PRE_MIGRATION_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
};

//
// internal message to migrate a user to another xpserver
//
#define XONLINE_PRESENCE_FULL_MIGRATION_VERSION 2

struct P_USER_FULL_MIGRATION_MSG : public BASE_MSG_HEADER
{
    DWORD dwVersion;
    DWORD dwMigrationFlags;
    DWORD dwNow;

    // base record
    ULONGLONG qwUserID;
    ULONGLONG qwNonce;
    DWORD dwLastActive;
    MSGTIME mtUserStateChanged;
    DWORD dwLastSeenTitleID;
    DWORD dwFlags;
    ULONGLONG qwWebID;
    DWORD dwState;
    WORD cMessagesToday;
    WORD cRecipientsToday;
    MSGTIME mtMessageThrottle;
    WORD cBuddies;
    WORD cNeverList;
    DWORD dwBuddyListVersion;
    DWORD cWatchers;
    DWORD cbAcctName;
    CHAR szAcctName[MAX_ACCTNAME_BYTES];

    BOOL fOnlineRecordExists;

    // ULONGLONG rgBuddies[cBuddies];
    // ULONGLONG rgNevers[cNeverList];
    // ULONGLONG rgWatchers[cWatchers];

    // P_ONLINE_PRESENCE_RECORD_MSG onlineRecord;
};

struct P_ONLINE_PRESENCE_RECORD_MSG
{
    // online record
    SGADDR sgaddr;
    DWORD dwClientVersion;
    DWORD dwTitleID;
    DWORD dwAltTitleID1;
    DWORD dwAltTitleID2;
    DWORD dwAltTitleID3;
    DWORD dwAltTitleID4;
    DWORD dwTitleVersion;
    DWORD dwTitleRegion;
    XNADDR xnaddr;
    XNKID xkid;
    XNKEY xnkey;
    IN_ADDR ipaXbox;
    WORD ipportXbox;
    DWORD dwAliveTime;
    DWORD dwPlayStart;
    DWORD dwTitleStart;
    DWORD dwAuthDataFlags;
    BYTE szLocale[XONLINE_PRESENCE_LOCALE_SIZE];
    ULONGLONG qwVersionFlags;

    // State info
    ULONGLONG qwMatchSessionID;
    DWORD cbTitleStuff;
    DWORD cbRichPresence;
    DWORD cbPresenceData;
    DWORD cbNickname;
    BYTE rgbNickname[MAX_NICKNAME_BYTES];

    // Reporting data
    WORD wDequeues;
    WORD wStates;

    // Invitation info
    DWORD dwInviteTitleID;
    ULONGLONG qwInviteSessionID;
    FILETIME ftInviteSent;
    DWORD cInvitees;

    // Block list info (Mute List)
    DWORD dwBlockListVersion;

    // Watch lists
    DWORD cWatches;

    // Messaging members
    DWORD dwNextXMsgItemID;

    // QVals
    DWORD dwSeqQVals;
    DWORD dwSeqXMsgAddQVal;
    DWORD dwSeqXMsgDeleteQVal;
    DWORD rgdwQVals[15];    // TODO:  find a way to make this compile using QVAL_COUNT instead of 15.

    // The user's actual Queues
    DWORD dwTotalQLength;
    DWORD dwNextItemID;

    // ULONGLONG rgInvitees[cInvitees];
    // ULONGLONG rgWatches[cWatches];
    // BYTE rgbPresenceData[cbPresenceData];

    // P_QUEUE_ITEM_MSG rgQueueItems[dwTotalQLength];

};


struct P_QUEUE_ITEM_MSG
{
    DWORD dwQueueType;
    DWORD dwItemID;
    DWORD dwTimestamp;
    BOOL  fDequeued;
    DWORD cbData;

    // BYTE rgbData[cbData];
};

//
// internal message to gather users' state from the other xpservers
//
struct P_GET_PRESENCE_INFO_MSG : public BASE_MSG_HEADER
{
    DWORD dwContext;
    ULONGLONG qwSenderID;
    DWORD cdwUsers;

    // ULONGLONG rgUsers[cdwUsers]; (for request)
    // -- OR --
    // P_PRESENCE_INFO_DATA_MSG rgReplies[cdwUsers]; (for reply)
};

//
// internal message to gather users' state from the other xpservers
//
struct P_PRESENCE_INFO_DATA_MSG
{
    ULONGLONG qwUserID;
    DWORD dwState;
    DWORD dwTitleID;
    MSGTIME mtLastActive;
    ULONGLONG qwSessionID;
    WORD cbStateData;
    DWORD cbRichPresence;
    char szGamerTag[XONLINE_GAMERTAG_SIZE];
    //BYTE pStateData[cbStateData];
    //BYTE pRichPresence[cbRichPresence];
};

//
// Invalidate the presence cache for a user
//
struct P_INVALIDATE_USER_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
};

//
// Find a user by userID or gamertag
//
struct P_FIND_USER_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;                         // Userid making the request

    ULONGLONG qwFindID;                         // Userid to find
    char szGamerTag[XONLINE_GAMERTAG_SIZE];     // Gamertag to find
};

//
// IResponse to a FindUser message
//
struct P_FIND_USER_REPLY_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwFoundID;                        // Userid found
    char szGamerTag[XONLINE_GAMERTAG_SIZE];     // Gamertag found
};

//
// per-user data blob for find_users api
//
struct P_FIND_USERS_DATA
{
    ULONGLONG qwUserID;
    char szGamerTag[XONLINE_GAMERTAG_SIZE];
};

//
// Find a user by userID or gamertag
//
struct P_FIND_USERS_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;                         // Userid making the request
    DWORD cdwQueries;

    // P_FIND_USERS_DATA[cdwQueries];
};

//
// IResponse to a FindUser message
//
struct P_FIND_USERS_REPLY_MSG : public BASE_MSG_HEADER
{
    DWORD cdwResults;

    // P_FIND_USERS_DATA[cdwResults];
};

//
// Delete a buddy from my buddy list
//
struct P_DELETE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwBuddyID;
};

//
// Accept a request to be someone's buddy
//
struct P_ACCEPT_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwBuddyID;
};

//
// Reject a request to be someone's buddy
//
struct P_REJECT_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwBuddyID;
    BOOL fNever;
};

//
// Add a user to my blocklist
//
struct P_BLOCK_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwBlockID;
};

//
// Remove the a user from my blocklist
// If qwBlockID == 0, clear the entire block list.
//
struct P_UNBLOCK_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwBlockID;
};

struct P_INVITE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
    ULONGLONG qwMatchSessionID;
    WORD  cInvitees;
    // ULONGLONG rgqwInvitees[ cInvitees ];
};

struct P_INVITE_2_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwSenderContext;
    DWORD dwTitleID;
    DWORD dwMessageFlags;
    WORD cInvitees;
    WORD cbDetails;

    // ULONGLONG rgqwInvitees[ cInvitees ];
    // BYTE pbDetails[cbDetails];
};

struct P_CANCEL_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwMatchSessionID;
    WORD  cInvitees;
    // ULONGLONG rgqwInvitees[ dwNumInvitees ];
};

struct P_INVITE_ANSWER_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwHostID;
    ULONGLONG qwMatchSessionID;
    WORD wAnswer;
};

//
// This supplies the latest nickname info for a user
//
struct P_NICKNAME_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    WORD cbNickname;
    // byte rgbNickName[];              // Binary
};

//
// This supplies the latest state info for a user
//
struct P_STATE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwState;
    ULONGLONG qwMatchSessionID;
    WORD cbTitleStuff;
    // byte rgbTitleStuff[];            // Binary
};

//
// STructure encapsulating all rich presence data. This must
//  match the bottom parts of P_STATE_2_MSG and
//  P_GET_STATE_REPLY_MSG structures, as this is passed
//  around as an opaque entity in the middle tier.
//
struct P_RICH_PRESENCE
{
    // format string specifier
    DWORD titlePresence;

    WORD cContexts;
    WORD cProperties;

    // GI_CONTEXT  rgContexts[];         // Array of contexts
    // GI_PROPERTY rgProps[];            // Array of properties
};

//
//
// This supplies the latest state info for a user
//
struct P_STATE_2_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwState;
    ULONGLONG qwMatchSessionID;

    // Xenon state conveys title changes
    DWORD dwTitleID;
    DWORD cbRichPresence;

    // formatted blob that we write to memcache.
    WORD cbMemcacheBlob;

    // Rich presence
    P_RICH_PRESENCE rp;

    // BYTE rgbMemcacheBlob[cbMemcacheBlob];
};


//
// Fetch the latest state info for a user
//
struct P_GET_STATE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
};

//
// Reply from a P_GET_STATE_MSG
//
struct P_GET_STATE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;

    DWORD dwState;
    ULONGLONG qwMatchSessionID;

    // Xenon state conveys title changes
    DWORD dwTitleID;

    // Rich presence
    P_RICH_PRESENCE rp;
};

// Inform the P server that the given user just went offline.
//
struct P_DEAD_USER_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
};

//
// Inform the P server that the given XBox just went offline, so any users
// who were on this XBox should be considered offline also.
//
struct P_DEAD_XBOX_MSG : public BASE_MSG_HEADER
{
};

//
// Inform the P server that the given SG just went offline, so any users
// who were on this SG should be considered offline also.
//
struct P_DEAD_SG_MSG : public BASE_MSG_HEADER
{
};

//
// This tells the destination user's P server that the listed source users
// have added a subscription for the destination user and are expected to
// subscribe back if online
//
struct P_ANNOUNCE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG   qwDestUserID;                              // sender PUID
    BOOL        fAlert;                                    // should we generate alerts on this announce?
    DWORD       dwTitleID;                                 // sender titleID
    char        szGamerTag[XONLINE_GAMERTAG_SIZE];         // sender gamertag
    WORD        cSourceUserIDs;
    // ULONGLONG qwSourceUserIDs[ dwCountSourceUsers ];
};

//
// This tells the destination user's P server that the listed source users
// have added a subscription for the destination user
//
struct P_SUBSCRIBED_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwDestUserID;
    WORD  cSourceUserIDs;
    // ULONGLONG qwSourceUserIDs[ dwCountSourceUsers ];
};

//
// This tells the destination users' P server that the source user just went
// offline, which implies that any subscription for the source user should
// be removed.
//
struct P_UNSUBSCRIBE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwSourceUserID;
    WORD  cDestUserIDs;
    // ULONGLONG qwDestUserIDs[ dwCountDestUsers ];
};

//
// Tell your new buddy's P server that you made a request to become buddies.
//
struct P_ADDED_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwBuddyID;
    DWORD dwVersion;
    WORD  cbBuddyAcctName;
    // char szBuddyAcctName[ cbBuddyAcctName ];  // ASCII string null terminated
};

//
// Tell your new buddy's P server that you accepted his request to become buddies.
//
struct P_ACCEPTED_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwBuddyID;
    DWORD dwVersion;
    WORD  cbBuddyAcctName;
    // char szBuddyAcctName[ cbBuddyAcctName ];  // ASCII string null terminated
};

//
// Tell your ex-buddy's P server that you are no longer buddies.
//
struct P_REMOVED_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwBuddyID;
    DWORD dwVersion;
};

//
// Kick a user off the system
//
struct P_KICK_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    BOOL fFlushTickets;
};

struct P_PURGE_USER_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
};

struct P_PURGE_USER_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    CHAR szGamertag[XONLINE_GAMERTAG_SIZE];
};

struct P_WEB_FRIENDS_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
};

struct P_GET_FRIENDS_LIST_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwSenderID;
    ULONGLONG qwTargetID;
};

struct P_GET_FRIENDS_LIST_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    ULONGLONG qwUserID;
    DWORD dwVersion;
    DWORD cdwFriends;

    // P_GET_FRIENDS_LIST_REPLY_DATA rgFriends[cdwFriends];
};

struct P_GET_FRIENDS_LIST_REPLY_DATA
{
    ULONGLONG qwFriendID;
    DWORD dwStatus;
    DWORD dwOnlineState;
    DWORD dwTitleID;
    MSGTIME mtLastActive;
    WORD cbStateData;
    DWORD cbRichPresence;
    char szGamerTag[XONLINE_GAMERTAG_SIZE];

    // BYTE rgbStateData[cbStateData];
    // BYTE rgbRichPresence[cbRichPresence];
};

struct P_WEB_ALIVE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
};

struct P_WEB_ALIVE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    ULONGLONG qwUserID;
};

struct P_WEB_ANNOUNCE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwDestUserID;
    WORD  cSourceUserIDs;
    // ULONGLONG qwSourceUserIDs[ dwCountSourceUsers ];
};

struct P_WEB_SUBSCRIBED_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwDestUserID;
    WORD  cSourceUserIDs;
    // ULONGLONG qwSourceUserIDs[ dwCountSourceUsers ];
};

struct P_WEB_UNSUBSCRIBE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwSourceUserID;
    WORD  cDestUserIDs;
    // ULONGLONG qwDestUserIDs[ dwCountDestUsers ];
};

struct P_CONNECTION_HEALTH_MSG : public BASE_MSG_HEADER
{
    DWORD dwVersion;
    DWORD dwFlags;
};

struct P_CONNECTION_HEALTH_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    DWORD dwFlags;
};

struct P_PEER_SESSION_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    ULONGLONG qwHostUserID;
};

struct P_PEER_SESSION_REPLY_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwHostUserID;

    DWORD dwTitleID;
    DWORD dwTitleVersion;
    DWORD dwTitleRegion;

    XNADDR xnaddr;
    XNKID xkid;
    XNKEY xnkey;
};

struct P_REPLY_TEAM
{
    ULONGLONG qwTeamID;
    DWORD dwNumMembers;
    WORD cbTeamName;
    WORD cbTeamDescription;
    WORD cbTeamMotto;
    WORD cbTeamURL;
    WORD cbTeamData;
    FILETIME ftCreated;

    // WCHAR wszTeamName[cbTeamName]
    // WCHAR wszTeamDescription[cbTeamDescription]
    // WCHAR wszTeamMotto[cbTeamMotto]
    // WCHAR wszTeamURL[cbTeamURL]
    // BYTE pbTeamData[cbTeamData]
};

struct P_REPLY_USER_TEAM
{
    ULONGLONG qwTeamID;
    BOOL fMember;
    WCHAR wszTeamName[MAX_TEAM_NAME_CHAR];
};


struct P_REPLY_TEAM_MEMBER
{
    ULONGLONG qwMemberID;
    BYTE cbMemberName;
    BOOL fMember;
    DWORD dwMemberPriv;
    WORD cbMemberData;
    FILETIME ftJoined;

    // CHAR szMemberName[cbMemberName]
    // BYTE pbMemberData[cbMemberData]
};

struct P_TEAM_TICKET
{
    ULONGLONG qwUserID;
    WORD cTeams;
    WORD cbSignature;

    // ULONGLONG rgqwTeamIDs[];    // actual length dictated by cTeams, max MAX_TEAMS
    // BYTE rgbSignature[];        // actual length dictated by cbSignature. For now fixed at 8
};


struct P_TEAM_LIST_TEAMS_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
    DWORD cTeamIDs;
    // ULONGLONG rgqwTeamIDs[]
};

struct P_TEAM_LIST_TEAMS_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    DWORD cTeams;
    //P_REPLY_TEAM rgsTeams[]
};

struct P_TEAM_LIST_USER_TEAMS_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
};

struct P_TEAM_LIST_USER_TEAMS_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    DWORD cTeams;
    //P_REPLY_USER_TEAM rgsUserTeams[]
};


struct P_TEAM_LIST_MEMBERS_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
    ULONGLONG qwTeamID;
    BOOL fShowRecruits;
};

struct P_TEAM_LIST_MEMBERS_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    ULONGLONG qwTeamID;
    WORD cMembers;
    //P_REPLY_TEAM_MEMBER rgsMembers[]
};

struct P_TEAM_CREATE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;

    DWORD dwMaxMembers;
    WORD cbTeamName;
    WORD cbTeamDescription;
    WORD cbTeamMotto;
    WORD cbTeamURL;
    WORD cbTeamData;
    WORD cbCreatorData;

    // WCHAR wszTeamName[cbTeamName]
    // WCHAR wszTeamDescription[cbTeamDescription]
    // WCHAR wszTeamMotto[cbTeamMotto]
    // WCHAR wszTeamURL[cbTeamURL]
    // BYTE pbTeamData[cbTeamData]
    // BYTE pbCreatorData[cbCreatorData]
};

struct P_TEAM_CREATE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    ULONGLONG qwTeamID;
    FILETIME ftCreated;
};

struct P_TEAM_DELETE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
    ULONGLONG qwTeamID;
};

struct P_TEAM_DELETE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

struct P_TEAM_REMOVE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
    ULONGLONG qwTeamID;
    ULONGLONG qwMemberID;
};

struct P_TEAM_REMOVE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

struct P_TEAM_MANAGE_TEAM_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
    ULONGLONG qwTeamID;
    WORD cbTeamName;
    WORD cbTeamDescription;
    WORD cbTeamMotto;
    WORD cbTeamURL;
    WORD cbTeamData;

    // WCHAR wszTeamName[cbTeamName]
    // WCHAR wszTeamDescription[cbTeamDescription]
    // WCHAR wszTeamMotto[cbTeamMotto]
    // WCHAR wszTeamURL[cbTeamURL]
    // BYTE pbTeamData[cbTeamData]
};

struct P_TEAM_MANAGE_TEAM_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

struct P_TEAM_MANAGE_MEMBER_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
    ULONGLONG qwTeamID;
    ULONGLONG qwMemberID;
    DWORD dwMemberPriv;
    WORD cbMemberData;

    // BYTE pbMemberData[cbMemberData]
};

struct P_TEAM_MANAGE_MEMBER_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

struct P_TEAM_RECRUIT_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
    ULONGLONG qwTeamID;
    ULONGLONG qwMemberID;
    CHAR szMemberName[XONLINE_GAMERTAG_SIZE];
    DWORD dwMemberPriv;
    DWORD dwMessageFlags;
    WORD cbMemberData;
    WORD cbDetails;

    // BYTE pbDetails[cbDetails];
    // BYTE pbMemberData[cbMemberData]
};

struct P_TEAM_RECRUIT_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

struct P_TEAM_JOIN_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
    ULONGLONG qwTeamID;
    DWORD dwRecruitMsgID;
    BYTE bAnswer;
};

struct P_TEAM_JOIN_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

struct P_TEAM_GET_TICKET_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
};

struct P_TEAM_GET_TICKET_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    P_TEAM_TICKET sTeamTicket;
};

struct P_PEER_SUBSCRIBE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    WORD cSrcUserIDs;
    //ULONGLONG qwSrcUserIDs[];
};

struct P_PEER_SUBSCRIBE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

struct P_PEER_UNSUBSCRIBE_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
};

struct P_PEER_UNSUBSCRIBE_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
};

struct P_PEER_SUBSCRIBE_EX_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwUserID;
    DWORD dwFlags;
    WORD cUserIDs;
    //ULONGLONG rgqwUserIDs[cUsersID];
};

struct P_PEER_SUBSCRIBE_EX_DATA
{
    ULONGLONG qwUserID;
    DWORD dwState;
    DWORD dwTitleID;
    MSGTIME mtUserTime;
    CHAR szGamertag[XONLINE_GAMERTAG_SIZE];
};

struct P_PEER_SUBSCRIBE_EX_REPLY_MSG : public BASE_MSG_HEADER
{
    HRESULT hr;
    WORD cResults;
    // P_PEER_SUBSCRIBE_EX_DATA rgResults[cResults];
};

struct P_WATCH_START_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwDestUserID;
    WORD  cSourceUserIDs;
    // ULONGLONG qwSourceUserIDs[ dwCountSourceUsers ];
};

struct P_WATCH_STOP_MSG : public BASE_MSG_HEADER
{
    ULONGLONG qwDestUserID;
    WORD  cSourceUserIDs;
    // ULONGLONG qwSourceUserIDs[ dwCountSourceUsers ];
};

//
// Notifications
//
struct P_LIST_CHANGE_ITEM
{
    DWORD dwListVersion;
    ULONGLONG qwTargetID;
    WORD  wOperationID;
    HRESULT hr;
    WORD  cbTargetAcctName;
    // char szTargetAcctName[ cbTargetAcctName ];  // ASCII string null terminated
};

struct P_PRESENCE_ITEM
{
    ULONGLONG qwBuddyID;
    DWORD dwTitleID;
    DWORD dwState;
    ULONGLONG qwMatchSessionID;
    WORD  cbNickname;
    WORD  cbTitleStuff;
    // byte rgbNickName[];              // Binary
    // byte rgbTitleStuff[];            // Binary
};

struct P_INVITATION_ITEM
{
    ULONGLONG qwHostID;
    ULONGLONG qwMatchSessionID;
    DWORD dwTitleID;
    FILETIME ftSent;
};

struct P_INVITATION_ANSWER_ITEM
{
    ULONGLONG qwInviteeID;
    ULONGLONG qwMatchSessionID;
    FILETIME ftSent;
    WORD  wAnswer;
};

struct P_PEER_PRESENCE_ITEM
{
    ULONGLONG qwUserID;
    DWORD dwTitleID;
    DWORD dwState;
    ULONGLONG qwMatchSessionID;
    WORD  cbTitleStuff;
    // byte rgbTitleStuff[];            // Binary
};

struct P_PRESENCE_2_ITEM
{
    ULONGLONG   qwUserID;
    DWORD       dwTitleID;
    DWORD       dwState;
    ULONGLONG   qwMatchSessionID;
    MSGTIME     mtUserTime;
    WORD        cbRichPresence;
    WORD        cbData;
    // byte     szRichPresence[];       // utf-8 encoded
    // byte     rgbData[];
};

// ====================================================================
// Alerts
//
#define XONLINE_ALERT_CLASS_MESSAGING             ((BYTE) 0)
#define XONLINE_ALERT_CLASS_PRESENCE              ((BYTE) 1)

#define XONLINE_ALERT_TYPE_TITLE_CUSTOM           ((WORD) (XONLINE_ALERT_CLASS_MESSAGING << 8) | XONLINE_MSG_TYPE_TITLE_CUSTOM)
#define XONLINE_ALERT_TYPE_FRIEND_REQUEST         ((WORD) (XONLINE_ALERT_CLASS_MESSAGING << 8) | XONLINE_MSG_TYPE_FRIEND_REQUEST)
#define XONLINE_ALERT_TYPE_GAME_INVITE            ((WORD) (XONLINE_ALERT_CLASS_MESSAGING << 8) | XONLINE_MSG_TYPE_GAME_INVITE)
#define XONLINE_ALERT_TYPE_TEAM_RECRUIT           ((WORD) (XONLINE_ALERT_CLASS_MESSAGING << 8) | XONLINE_MSG_TYPE_TEAM_RECRUIT)
#define XONLINE_ALERT_TYPE_COMP_REMINDER          ((WORD) (XONLINE_ALERT_CLASS_MESSAGING << 8) | XONLINE_MSG_TYPE_COMP_REMINDER)
#define XONLINE_ALERT_TYPE_COMP_REQUEST           ((WORD) (XONLINE_ALERT_CLASS_MESSAGING << 8) | XONLINE_MSG_TYPE_COMP_REQUEST)
#define XONLINE_ALERT_TYPE_LIVE_MESSAGE           ((WORD) (XONLINE_ALERT_CLASS_MESSAGING << 8) | XONLINE_MSG_TYPE_LIVE_MESSAGE)

#define XONLINE_ALERT_TYPE_LOGON                  ((WORD) (XONLINE_ALERT_CLASS_PRESENCE  << 8) | 0)



#pragma pack(push, 1)
typedef struct _XONLINE_ALERT {
    DWORD       dwTitleID;                                 // sender titleID
    WORD        wType;                                     // alert Type
    WORD        wFlags;                                    // alert Flags
    WORD        wRecipients;                               // count of recipients
    BYTE        cbSender;                                  // size of szGamertag
    BYTE        cchData;                                   // size of szData in wchars
    ULONGLONG   qwSenderUserID;                            // sender userID
    // struct {
    //     ULONGLONG    qwWebID;                           // recipients webIDs
    //     ULONGLONG    qwUserID;                          // recipients userIDs
    // } recipients[wRecipients]
    // WCHAR    wszAlertData[cchData];                     // optional Alert data
    // CHAR     szSenderGamertag[cbSender];                // sender Gamertag
} XONLINE_ALERT, *PXONLINE_ALERT;
#pragma pack(pop)


#define XONLINE_MAX_ALERT_SIZE                      1432   // max size of a UDP packet



// ====================================================================
// Ticket list information
//

#define TEAM_TICKETS_TYPE       0x0001
#define MAXIMUM_TEAM_TICKETS    1024

struct P_TEAM_TICKETS
{
    WORD wType;    // TEAM_TICKETS_TYPE
    WORD wLength;  // number of bytes following this WORD
    WORD cTickets; // number of tickets (must be <= MAXIMUM_TEAM_TICKETS)

    //P_TEAM_TICKET rgTickets[];
};

#define MAX_TEAM_TICKET_SIGNATURE_SIZE      8
#define MAX_TEAM_TICKET_VARIABLE_SIZE       ((sizeof(ULONGLONG) * XONLINE_MAX_TEAM_COUNT) + MAX_TEAM_TICKET_SIGNATURE_SIZE)
#define MAX_TEAM_TICKET_SIZE                (sizeof(P_TEAM_TICKET) + MAX_TEAM_TICKET_VARIABLE_SIZE)
#define MAX_LOCAL_TEAM_TICKETS_SIZE         (sizeof(P_TEAM_TICKETS) + (XONLINE_MAX_LOGON_USERS * MAX_TEAM_TICKET_SIZE))


#pragma pack(pop)

#endif // __cplusplus

// ====================================================================
// XOnline Matchmaking
//

#define X_ATTRIBUTE_RESERVED1_MASK          0x70000000
#define X_ATTRIBUTE_RESERVED2_MASK          0x000F0000
#define X_ATTRIBUTE_RESERVED3_MASK          0x0F000000

#define X_MATCH_PROTOCOL_VERSION        0x01000000 // 1.0.0000
#define X_MIN_SEARCH_RESULT_COLUMNS     8

//
//  Reserved title search sproc indices
//
#define X_SSINDEX_GET_SESSION             0xFFFFFFFF   // special sproc to retrieve session by session id
#define X_SSINDEX_GET_SESSION_ATTRIBUTES  0xFFFFFFFE   // special sproc to retrieve session by session id with attribute data
#define XMATCH_QUERYID_FLAG_SUMMARY_QUERY 0x80000000
#define XMATCH_QUERYID_FLAG_RESERVED      0x7FFF0000

//----------------------------------------------------------------------------+
//  Structures
//

#pragma pack(push, 1)


//
//  This structure defines a session.  When used on the client, will be
//  included in a larger structure pre-pended with an async task struct.
//  The following structure is identical to the host advertisement wire
//  protocol.
//  The raw data for session title, application data and attributes will
//  typically follow this structure in the same area of memory, and on the
//  wire.
//
typedef struct _XMATCH_SESSION
{
    DWORD               dwMessageLength;
    XNKID               SessionID;
    DWORD               dwTitleID;
    XNADDR              HostAddress;
    DWORD               dwPublicOpen;
    DWORD               dwPrivateOpen;
    DWORD               dwPublicFilled;
    DWORD               dwPrivateFilled;
    DWORD               dwNumAttributes;
} XMATCH_SESSION, *PXMATCH_SESSION;

//
//  This structure defines the information returned to the client
//  after a session has been created.
//
typedef struct _XMATCH_SESSION_INFO
{
    XNKID               SessionID;
    XNKEY               KeyExchangeKey;
} XMATCH_SESSION_INFO, *PXMATCH_SESSION_INFO;

//
//  This structure is passed up to delete a session.
//
typedef struct _XMATCH_SESSION_DELETE
{
    DWORD               dwMessageLength;
    XNKID               SessionID;
    DWORD               dwTitleID;
} XMATCH_SESSION_DELETE, *PXMATCH_SESSION_DELETE;

//
//  This structure defines the information passed to the server
//  to initiate a search for a game session.
//

#define XONLINE_MATCH_FLAG_NAT_TYPE_MASK 0x0003
#define XONLINE_MATCH_FLAGS_RESERVED     0xFFFC

typedef struct _XMATCH_SEARCH
{
    DWORD                dwMessageLength;
    DWORD                dwTitleID;
    DWORD                dwProcedureIndex;
    XNADDR               ClientAddress;
    WORD                 wNumUsers;
    WORD                 wFlags;
    DWORD                dwNumParameters;
} XMATCH_SEARCH, *PXMATCH_SEARCH;

//
//  This structure defines a session split request on the wire.
//
//  The following structure is similar to the host advertisement wire
//  protocol with the addition of requiring an existing session ID
//  which must exist in one of the partitions for the specified title ID.
//  SplitSessionID must be a valid known match session.
//
//  The return from a split request is a single XMATCH_SEARCHRESULT
//  structure.
//
typedef struct _XMATCH_SPLIT
{
    DWORD               dwMessageLength;
    XNKID               SessionID;
    XNKID               SplitSessionID;
    DWORD               dwTitleID;
    XNADDR              HostAddress;
    DWORD               dwPublicOpen;
    DWORD               dwPrivateOpen;
    DWORD               dwPublicFilled;
    DWORD               dwPrivateFilled;
    DWORD               dwNumAttributes;
} XMATCH_SPLIT, *PXMATCH_SPLIT;

#pragma pack(pop)


// ====================================================================
// XOnline String Server
//

#pragma pack(push, 1)

#define MAX_STRINGSVR_STRING_LEN 512 // characters

#define STRING_LOOKUP_URL "/msgserver/getstring.ashx"

struct STRING_LOOKUP_REQUEST
{
    DWORD dwTitleID;
    WORD  wLanguage;
    WORD wNumStrings;
    // rgdwStringIDs[ wNumStrings ];
};

struct STRING_DATA
{
    WORD wStringSize;
    // char szString[ wStringSize ];
};

struct STRING_LOOKUP_RESPONSE
{
    WORD wNumStrings;
    // STRING_DATA rgStringData[ wNumStrings ];
};

struct LANGUAGE_STRING
{
    WORD wLanguage;
    WORD wStringSize;
    // char szString[ wStringSize ];
};

#define STRING_ADD_URL "/msgserver/addstring.ashx"

struct STRING_ADD_REQUEST
{
    DWORD dwTitleID;
    DWORD dwStringID; // Use 0xFFFFFFFF to have the service pick an available ID
    FILETIME ftExpire;
    WORD  wDefaultLanguage;
    BYTE  cLangStrings;
    BYTE  fVetText;
    // LANGUAGE_STRING rgLangStrings[ cLangStrings ];
};

struct STRING_ADD_RESPONSE
{
    DWORD dwStringID;
};

#define STRING_VET_URL "/msgserver/vetstring.ashx"

struct STRING_VET_REQUEST
{
    DWORD dwTitleID;
    WORD  wLanguage;
    WORD wNumStrings;
    // STRING_DATA rgStringData[ wNumStrings ];
};

struct STRING_VET_RESPONSE
{
    WORD wNumStrings;
    // HRESULT rghrString[ wNumStrings ];
};

#define STRING_V1_TITLE_ID_URL "/msgserver/msgserver.ashx"

struct STRING_V1_TITLE_ID_REQUEST
{
    WORD wType; // Always 1
    WORD wLanguage;
    WORD wNumTitles;
    // DWORD rgdwTitleIDs[ wNumTitles ];
};

#pragma pack(pop)


// ====================================================================
// XOnline Feedback
//

#pragma pack(push, 1)

#define FEEDBACK_XRL "/fbserver/fbserver.ashx"

typedef struct {
    ULONGLONG   qwSenderPUID;
    ULONGLONG   qwTargetPUID;
    DWORD       dwTitleID;
    BYTE        bFeedbackType;
    BYTE        bTextLength;
} XONFEEDBACK_SEND_REQUEST, *PXONFEEDBACK_SEND_REQUEST;

#pragma pack(pop)


// ====================================================================
// XOnline Billing
//

//
// Wire structures can't be shared with the c# ISAPIs, so
// this section has been moved to the top of billing.cpp. Visit us
// there at our new home!
//

// ====================================================================
// XOnline Statistics
//

#pragma pack(push, 1)

struct XSTATS_MSG_SETDATA
{
    DWORD dwTitleId;
    ULONGLONG ullUserId;
    DWORD dwLeaderBoardType;
    DWORD dwAttrCount;
};

struct XSTATS_MSG_ATTRIBUTEDATA
{
    WORD wAttrId;
    BYTE bAttrType;
};

struct XSTATS_MSG_GETDATA
{
    DWORD dwTitleId;
    ULONGLONG ullUserId;
    DWORD dwLeaderBoardType;
    DWORD dwAttrCount;
    // (implicit) WORD rgAttrId[];
};

struct XSTATS_MSG_RESP_GETDATA
{
    ULONGLONG ullUserId;
    DWORD dwLeaderBoardType;
};

struct XSTATS_MSG_ENUMLEADERBOARD
{
    DWORD dwTitleId;
    DWORD dwLeaderBoardType;
    ULONGLONG ullPivot;
    BYTE fUser;
    DWORD dwPageSize;
    DWORD dwAttrCount;
    // (implicit) WORD rgAttrId[];
};

struct XSTATS_MSG_RESP_ENUMLEADERBOARD
{
    DWORD dwLeaderboardSize;
    DWORD dwRespUserCount;
    DWORD dwAttrPerUser;
    // (implicit) XSTATS_MSG_RESP_ENUMLEADERBOARD_USER rgUsers[dwRespUserCount];
};

struct XSTATS_MSG_RESP_ENUMLEADERBOARD_USER
{
    ULONGLONG ullUserId;
    DWORD dwRank;
    LONGLONG llRating;
    BYTE bXNameSize;
    BYTE bNicknameSize;
    // (implicit) CHAR rgXName[];
    // (implicit) WCHAR rgNickname[];
    // (implicit) XSTATS_MSG_ATTRIBUTEDATA rgAttr[];
};

struct XSTATS_MSG_RESET
{
    DWORD dwTitleId;
    ULONGLONG ullUserId;
    DWORD dwLeaderBoardType;
};

#define STAT_PARAM_NONE         0 // 0 byte value
#define STAT_PARAM_INT8         1 // 1 byte value
#define STAT_PARAM_INT16        2 // 2 byte value
#define STAT_PARAM_INT32        3 // 4 byte value
#define STAT_PARAM_INT64        4 // 8 byte value
#define STAT_PARAM_FLOAT        5 // 8 byte double precision value
#define STAT_PARAM_UTF8STRING   6 // UTF-8 encoded string
#define STAT_PARAM_PUID         7 // 8 byte value

struct XSTATS_MSG_STATPOST_PROC_PARAM
{
    BYTE bParamType;

    // parameter value
};

struct XSTATS_MSG_STATPOST_PROC
{
    WORD wProcedureId;
    WORD wParameterCount;

    // XSTATS_MSG_STATPOST_PROC_PARAM rgProcParams[];
};

struct XSTATS_MSG_STATPOST
{
    DWORD dwTitleId;
    WORD wProcedureCount;

    // XSTATS_MSG_STATPOST_PROC rgProcs[];
};

struct XSTATS_MSG_UNITSPEC
{
    DWORD dwLeaderBoardId;
    WORD wAttrCount;
    // (implicit) WORD rgAttrId[];
};

struct XSTATS_MSG_UNITGETDATA
{
    DWORD dwTitleId;
    ULONGLONG ullUnitMemberIds[4];
    WORD wSpecCount;
    // (implicit) XSTATS_MSG_UNITSPEC rgSpecs[];
};

struct XSTATS_MSG_RESP_UNITSPEC
{
    DWORD dwLeaderBoardId;
    WORD wAttrCount;
    // (implicit) XSTATS_MSG_ATTRIBUTEDATA rgAttrs[];
};

struct XSTATS_MSG_RESP_UNITGETDATA
{
    WORD wSpecCount;
    // (implicit) XSTATS_MSG_RESP_UNITSPEC rgSpecs[];
};

#define UNIT_ENUM_SORT_ACTIVITY     0x00000001
#define UNIT_ENUM_SORT_RATING       0x00000002

struct XSTATS_MSG_UNITENUM
{
    DWORD dwTitleId;
    DWORD dwLeaderBoardId;
    DWORD dwFlags;
    ULONGLONG ullMember;
    WORD wPageSize;
    WORD wAttrCount;
    // (implicit) WORD rgAttrId[];
};

struct XSTATS_MSG_RESP_UNIT
{
    ULONGLONG ullUnitMemberIds[4];
    // (implicit) WORD wSizeName1;
    // (implicit) char rgName1;
    // (implicit) WORD wSizeName2;
    // (implicit) char rgName2;
    // (implicit) WORD wSizeName3;
    // (implicit) char rgName3;
    // (implicit) WORD wSizeName4;
    // (implicit) char rgName4;
    // (implicit) WORD wAttrCount;
    // (implicit) XSTATS_MSG_ATTRIBUTEDATA rgAttrs[];
};

struct XSTATS_MSG_RESP_UNITENUM
{
    WORD wUnitCount;
    // (implicit) XSTATS_MSG_RESP_UNIT rgUnits[];
};

#pragma pack(pop)



// ====================================================================
// XOnline Arbitration
//

#pragma pack(push, 1)

#define XARB_PROTOCOL_VERSION   1

#define XARB_FLAG_IS_TOURNAMENT                     0x0001
#define XARB_FLAG_CAN_EXTEND_TIME                   0x0002
#define XARB_FLAG_USES_SESSION_HOST                 0x0004
#define XARB_FLAG_FOR_TEAMS                         0x0008
#define XARB_FLAG_FFA                               0x0010
#define XARB_FLAG_IS_PUBLISHER_TOURNAMENT           0x0020

#define XARB_FLAG_I_VOLUNTARILY_QUIT                0x8000
#define XARB_FLAG_I_WAS_HOST                        0x4000
#define XARB_FLAG_LOST_CONNECTIVITY                 0x2000
#define XARB_FLAG_LOST_CONNECTIVITY_SUBMITTED       0x1000
#define XARB_FLAG_TYPE_1_SUSPICIOUS_INFO_SUBMITTED  0x0800
#define XARB_FLAG_TYPE_2_SUSPICIOUS_INFO_SUBMITTED  0x0400
#define XARB_FLAG_TYPE_3_SUSPICIOUS_INFO_SUBMITTED  0x0200
#define XARB_FLAG_STATS_BUNDLE_SUBMITTED            0x0100
#define XARB_FLAG_TOURNAMENT_BUNDLE_SUBMITTED       0x0080





struct XARB_MSG_REGISTER
{
    WORD wProtocolVersion;
    WORD wRequestFlags;
    DWORD dwTitleID;
    ULONGLONG qwSessionID;
    ULONGLONG qwSessionNonce;
    WORD wMaxSessionSeconds;
    // (implicit) XARB_TEAMTICKETLIST TeamTicketList;
};

struct XARB_REGISTRANT
{
    ULONGLONG qwMachineID;
    BYTE bTrustworthiness;
    BYTE bNumUsers;
    // (implicit) XUID rgUsers[];
};

struct XARB_MSG_REGISTER_REPLY
{
    WORD wNumRegistrants;
    // (implicit) XARB_REGISTRANT rgRegistrants[];
};

struct XARB_MSG_TIMEEXTEND
{
    WORD wProtocolVersion;
    WORD wRequestFlags;
    DWORD dwTitleID;
    ULONGLONG qwSessionID;
    ULONGLONG qwSessionNonce;
    WORD wMaxSessionSecondsFromNow;
};

struct XARB_SUSPICIOUSINFO
{
    BYTE bMessageLength;
    // (implicit) char szMessage[];
    // (implicit) BYTE bNumRelatedMachineIDs
    // (implicit) ULONGLONG rgRelatedMachineIDs[];
    // (implicit) BYTE bNumRelatedUsers
    // (implicit) ULONGLONG rgRelatedUsers[];
};

struct XARB_MSG_REPORT
{
    WORD wProtocolVersion;
    WORD wRequestFlags;
    DWORD dwTitleID;
    ULONGLONG qwSessionID;
    ULONGLONG qwSessionNonce;
    // (implicit) BYTE bNumLostConnectivityMachineIDs;
    // (implicit) ULONGLONG rgLostConnectivityMachineIDs[];
    // (implicit) XARB_SUSPICIOUSINFO rgSuspiciousInfo1;
    // (implicit) XARB_SUSPICIOUSINFO rgSuspiciousInfo2;
    // (implicit) XARB_SUSPICIOUSINFO rgSuspiciousInfo3;
    // (implicit) DWORD dwStatsBundleByteCount;
    // (implicit) BYTE rgStatsBundle[];
    // (implicit) DWORD dwCompetitionBundleByteCount;
    // (implicit) BYTE rgCompetitionBundle[];
};

struct XARB_MSG_DEBUGRESULT
{
    WORD wProtocolVersion;
    WORD wRequestFlags;
    DWORD dwTitleID;
    ULONGLONG qwSessionID;
    ULONGLONG qwSessionNonce;
};

struct XARB_USERINFO
{
    ULONGLONG qwUserID;
    DWORD dwUserFlags;
    FLOAT UserTrust;
};

struct XARB_XBOXINFO
{
    BYTE bTimeExtendCount;
    BYTE bReportCount;
    WORD wReportFlags;
    ULONGLONG qwXboxID;
    INT iUserCount;
    // (implicit) XARB_USERINFO rgUsers[];
    // (implicit) double dTrust;
    // (implicit) BYTE bNormalizedTrust;
    // (implicit) INT iBundleIndex;
    // (implicit) INT iDisconnectedXboxCount;
    // (implicit) ULONGLONG rgDisconnectedXboxes[];
};

struct XARB_BUNDLE
{
    INT iIndex;
    DWORD dwCount;
    double dTotalTrust;
};

struct XARB_SUBMITTEDSUSPICIOUSINFO
{
    INT iType; // 1, 2, or 3
    INT iMessageLen;
    // (implicit) char szMessage[];
    // (implicit) INT iXboxCount;
    // (implicit) ULONGLONG rgXboxes[];
    // (implicit) INT iUserCount;
    // (implicit) ULONGLONG rgUsers[];
};

struct XARB_MSG_DEBUGRESULT_REPLY
{
    DWORD dwTitleID;
    ULONGLONG qwSessionID;
    ULONGLONG qwSessionNonce;

    // Title parameters
    double dBaseTrust;
    double dMinorityQuorum;
    double dUserTournamentAmplification;
    double dPublisherTournamentAmplification;
    DWORD dwBaseSessionTime;
    double dFermiK;

    WORD wFlags;
    WORD wMaxSessionSeconds;
    WORD wSecondsLeftTillTimeout;
    FILETIME ftStartTime;
    double dSessionSeconds;
    INT iXboxCount;
    // (implicit) XARB_XBOXINFO rgXboxes[];
    // (implicit) INT iTeamTicketCount;
    // (implicit) double dTotalTrust;
    // (implicit) DWORD dwReportCount;
    // (implicit) BYTE bArbitrated;
    // (implicit) INT iResult;
    // (implicit) INT iNonProblematicResult;
    // (implicit) FLOAT TrustModificationScale;
    // (implicit) INT iBundleCount;
    // (implicit) XARB_BUNDLE rgBundles[];
    // (implicit) INT iSubmittedBundleIndex;
    // (implicit) INT iSuspiciousInfoCount;
    // (implicit) XARB_SUBMITTEDSUSPICIOUSINFO rgSuspiciousInfo[];
};

#pragma pack(pop)

// PUID bases
const UINT64 PUID_BASE_MASK          = 0xFFFF000000000000;
const UINT64 PUID_BASE_USER          = 0x0009000000000000;
const UINT64 PUID_BASE_XBOX          = 0x0009000000000000;
const UINT64 PUID_BASE_XENON         = 0xFA00000000000000;
const UINT64 PUID_BASE_XENON_CONSOLE = 0xF000000000000000;
const UINT64 PUID_BASE_PC            = 0xFB00000000000000;
const UINT64 PUID_BASE_MOBILE        = 0xFC00000000000000;

#define IS_USER_PUID(puid)          ((puid & PUID_BASE_MASK) == PUID_BASE_USER)
#define IS_XBOX_MACHINE_PUID(puid)  ((puid & PUID_BASE_MASK) == PUID_BASE_XBOX)
#define IS_XENON_MACHINE_PUID(puid) ((puid & PUID_BASE_MASK) == PUID_BASE_XENON)
#define IS_PC_MACHINE_PUID(puid)    ((puid & PUID_BASE_MASK) == PUID_BASE_PC)
#define IS_PC_MOBILE_PUID(puid)     ((puid & PUID_BASE_MASK) == PUID_BASE_MOBILE)

// Title-id
#define IS_XENON_TITLE_ID(x) ((x & 0xFFFF) >= 0x07D1 && (x & 0xFFFF) < 0x0BB8)

// ---------------------------------------------------------------------------------------
// Platform types
// These constants are used by CAuthData3 and SGADDR2 to identify the platform type
// ---------------------------------------------------------------------------------------

#define XPLT_XBOX1      0
#define XPLT_XBOX360    1
#define XPLT_PC         2
#define XPLT_INTERNAL   3
#define XPLT_MOBILE     15

// ---------------------------------------------------------------------------------------
// Console Certificate
// ---------------------------------------------------------------------------------------

const int CONSOLE_PUBLIC_KEY_EXPONENT_SIZE   = 4;
const int CONSOLE_PUBLIC_KEY_MODULUS_SIZE    = 128;
const int CONSOLE_ID_SIZE                    = 5;
const int CONSOLE_PART_NUMBER_SIZE           = 8;
const int CONSOLE_CERT_PART_NUMBER_SIZE      = 11;
const int CONSOLE_CERTIFICATE_RESERVED_SIZE  = 6;
const int CONSOLE_CERTIFICATE_HASH_SIZE      = 20;
const int CONSOLE_CERTIFICATE_SIGNATURE_SIZE = 256;

// Console type flags
const int CONSOLE_CERTIFICATE_TYPE_DEVKIT       = 0x00000001;  // Devkit: runs red-signed binaries and has access to test environments only
const int CONSOLE_CERTIFICATE_TYPE_RETAIL       = 0x00000002;  // Retail: runs green-signed binaries and has access to test and retail environments
const int CONSOLE_CERTIFICATE_TYPE_TESTKIT      = 0x40000000;  // Testkit: can switch between devkit and retail kit modes
const int CONSOLE_CERTIFICATE_TYPE_TEST_SIGNED  = 0x80000000;  // Console certificate was signed using the test manufacturing key

const int PC_MACHINE_TYPE_NORMAL                = 0x00000000;  //default for normal PC machine accounts
const int PC_MACHINE_TYPE_LIMITED               = 0x00000001;  //to be placed in CertConsoleType - since this is only used on PCs this will not collide with CONSOLE_CERTIFICATE_TYPE_DEVKIT


#pragma pack(push, 1)

struct CONSOLE_PUBLIC_KEY
{
    BYTE abPublicExp[CONSOLE_PUBLIC_KEY_EXPONENT_SIZE]; // Big endian
    BYTE abModulus[CONSOLE_PUBLIC_KEY_MODULUS_SIZE];    // QWORD Big endian
};

// This is the new cert that conforms to spec. CONSOLE_CERTIFICATE will eventuall go away
typedef struct _XE_CONSOLE_CERTIFICATE
{
    USHORT              CertSize;                                       // Size of this sturcture (424)
    BYTE                ConsoleId[CONSOLE_ID_SIZE];                    // Uniquely ids console
    BYTE                ConsolePartNumber[CONSOLE_CERT_PART_NUMBER_SIZE];   // Identifies mfg part number
    BYTE                Reserved[CONSOLE_CERTIFICATE_RESERVED_SIZE];   // Reserved for future use
    ULONG               ConsoleType;                                   // States whether console is a retail or dev/test kit
    UINT64              ManufacturingDate;                             // Date of mfg for console
    CONSOLE_PUBLIC_KEY  ConsolePublicKey;                              // Console's Public Key
    BYTE                Signature[CONSOLE_CERTIFICATE_SIGNATURE_SIZE]; // RsaSign(MasterKey.Private, CertSize thru ConsolePublicKey)
} XE_CONSOLE_CERTIFICATE;

typedef struct _XE_CONSOLE_SIGNATURE
{
    XE_CONSOLE_CERTIFICATE Cert;
    BYTE                    Signature[CONSOLE_PUBLIC_KEY_MODULUS_SIZE];
} XE_CONSOLE_SIGNATURE;


#pragma pack(pop)

// ====================================================================
// Common structures for Kerberos pre-auth and authdata
//

#define XBOX_KERBEROS_REALM      "XBOX.COM"
#define MACS_KERBEROS_REALM      "MACS.XBOX.COM"
#define PASSPORT_KERBEROS_REALM  "PASSPORT.NET"

#define XBOX_KERBEROS_REALM_L      L"XBOX.COM"
#define MACS_KERBEROS_REALM_L      L"MACS.XBOX.COM"
#define PASSPORT_KERBEROS_REALM_L  L"PASSPORT.NET"

//
// Xbox special ASN.1 Pre-auth data types
//
#define KRB5_PADATA_XBOX_SERVICE_REQUEST_DEPRACATED   201
#define KRB5_PADATA_XBOX_SERVICE_ADDRESS_DEPRACATED   202
#define KRB5_PADATA_XBOX_ACCOUNT_CREATION             203
#define KRB5_PADATA_XBOX_PPA                          204
#define KRB5_PADATA_XBOX_ECHO                         205
#define KRB5_PADATA_XBOX_CLIENT_VERSION               206
#define KRB5_PADATA_XENON_MAC_REQUEST                 209
#define KRB5_PADATA_XENON_SERVICE_REQUEST2            210
#define KRB5_PADATA_XENON_SERVICE_ADDRESS2            211
#define KRB5_PADATA_PC_ACCOUNT_CREATION               212
#define KRB5_PADATA_PASSPORT_AUTHENTICATION           213
#define KRB5_PADATA_XENON_SERVICE_REQUEST3            214
#define KRB5_PADATA_XENON_SERVICE_ADDRESS3            215
#define KRB5_PADATA_XENON_PPA                         216
#define KRB5_PADATA_XENON_SERVICE_ADDRESS_FAILED      217
#define KRB5_PADATA_ENCRYPTED_PASSPORT_AUTHENTICATION 218
#define KRB5_PADATA_XENON_MAC_REQUEST2                219
#define KRB5_PADATA_PC_ACCOUNT_CREATION2              220

#define XONLINE_PPA_HASH_SIZE               20

#define XONLINE_PPA2_STORAGE_LENGTH         8

#define XONLINE_CLIENT_VERSION_SIGNATURE_SIZE         20
#define XONLINE_MAX_CLIENT_VERSION_SIZE              128

//
// SALT flags for pre-auth encryption
//
#define KERB_KDC_REQ_NONCE_CKSUM_SALT        1026
#define KERB_PA_CLIENT_VER_SALT              1027
#define KERB_PA_XBOX_SERVICE_REQUEST_SALT    1201
#define KERB_PA_XBOX_SERVICE_ADDRESS_SALT    1202
#define KERB_PA_XBOX_ACCOUNT_CREATION_SALT   1203
#define KERB_PA_PC_ACCOUNT_CREATION_SALT     1204
#define KERB_PA_PC_ACCOUNT_CREATION_REP_SALT 1205
#define KERB_PA_PASSPORT_AUTHENTICATION_SALT 1206

//
// Maximum services per logon
//
#define XONLINE_MAX_NUMBER_SERVICE              16
#define XONLINE_LEGACY_MAX_NUMBER_SERVICE       12
#define XONLINE_MAX_NUMBER_SERVICE_PER_TICKET   12

#define XONLINE_MAX_ALTERNATE_TITLE_ID      4
#define XONLINE_MAX_LIVE_ALTERNATE_TITLE_ID 4
#define XONLINE_MAX_SINGLE_BYTE_SERVICEIDS  12
#define XONLINE_MAX_DWORD_SERVICEIDS        4
#define XONLINE_MAX_SERVICE_ALTERNATE_TITLE_ID  4

//
// Privilege ID Space Definition
//   0 - 127 - Services
// 128 - 159 - Machine Privileges across all users
// 160 - 255 - User Privileges (unique to user)
//
#define XONLINE_MAX_PRIVILEGE_ID                256
#define XONLINE_NUM_PRIVILEGE_DWORDS            (XONLINE_MAX_PRIVILEGE_ID / (sizeof(DWORD)*8) )
#define XONLINE_NUM_PRIVILEGE_BYTES             (XONLINE_MAX_PRIVILEGE_ID / (sizeof(BYTE)*8) )
#define XONLINE_MAX_BASE_SERVICES_ID            128
#define XONLINE_NUM_BASE_SERVICES_DWORDS        (XONLINE_MAX_BASE_SERVICES_ID / (sizeof(DWORD)*8) )
#define XONLINE_NUM_BASE_SERVICES_BYTES         (XONLINE_MAX_BASE_SERVICES_ID / (sizeof(BYTE)*8) )
#define XONLINE_MAX_MACHINE_PRIVILEGES_ID       160
#define XONLINE_NUM_MACHINE_PRIVILEGES_DWORDS   ( (XONLINE_MAX_MACHINE_PRIVILEGES_ID - XONLINE_MAX_BASE_SERVICES_ID) / (sizeof(DWORD)*8) )
#define XONLINE_NUM_MACHINE_PRIVILEGES_BYTES    ( (XONLINE_MAX_MACHINE_PRIVILEGES_ID - XONLINE_MAX_BASE_SERVICES_ID) / (sizeof(BYTE)*8) )
#define XONLINE_NUM_USER_PRIVILEGES_DWORDS      ( (XONLINE_MAX_PRIVILEGE_ID - XONLINE_MAX_MACHINE_PRIVILEGES_ID) / (sizeof(DWORD)*8) )
#define XONLINE_NUM_USER_PRIVILEGES_BYTES       ( (XONLINE_MAX_PRIVILEGE_ID - XONLINE_MAX_MACHINE_PRIVILEGES_ID) / (sizeof(BYTE)*8) )
#define XONLINE_FIRST_USER_PRIVILEGE_DWORD_INDEX     (XONLINE_MAX_MACHINE_PRIVILEGES_ID/(sizeof(DWORD)*8))

#define XENON_SERVICE_STATUS_SUCCESS        ((BYTE) 0) // Equivalent to S_OK
#define XENON_SERVICE_STATUS_OTHER_SITE     ((BYTE) 1) // Equivalent to S_FALSE
#define XENON_SERVICE_STATUS_NOT_AUTHORIZED ((BYTE) 2) // Equivalent to XONLINE_E_LOGON_SERVICE_NOT_AUTHORIZED
#define XENON_SERVICE_STATUS_UNAVAILABLE    ((BYTE) 3) // Equivalent to XONLINE_E_LOGON_SERVICE_TEMPORARILY_UNAVAILABLE

// Up to 32 single byte service IDs may be requested in Xenon
#define XONLINE_XE_MAX_BYTE_SERVICEIDS      32
#define XONLINE_XE_MAX_BYTE_SERVICEIDS_2    128

#define BW_HYSTERESIS_MASK      0x000000FF
#define BW_BIT_PER_SEC_MASK     0xFFFFFF00

#define RESERVED_DWORDS_IN_XBOX_PA      8

#define XONLINE_XBOX_DASH_TITLE_ID     0xfffe0000
#define XONLINE_XENON_DASH_TITLE_ID    0xfffe07d1
#define XONLINE_PC_DASH_TITLE_ID       0x585207d1
#define XONLINE_NETFLIX_TITLE_ID       0x584807D5

//
// machine privilege bits
//

#define MPRIVILEGE_MIN                                      128

#define MPRIVILEGE_XONWATCH                                 128
#define MPRIVILEGE_EDITORIAL                                129
#define MPRIVILEGE_NULL_ENCRYPTION                          130
#define MPRIVILEGE_CHALLENGE_BYPASS                         131
#define MPRIVILEGE_GEOFENCE_EXEMPT                          132

#define MPRIVILEGE_MAX                                      160

//
// user privilege bits
//

#define XPRIVILEGE_MAX                                      255
#define XPRIVILEGE_MIN                                      209

// Add Friends
#define XPRIVILEGE_ADD_FRIEND                               255

// Sessions
#define XPRIVILEGE_MULTIPLAYER_SESSIONS                     254
#define XPRIVILEGE_MULTIPLAYER_ENABLED_BY_TIER              253

// Communications
#define XPRIVILEGE_COMMUNICATIONS                           252
#define XPRIVILEGE_COMMUNICATIONS_FRIENDS_ONLY              251

// sending video messages is restricted by tier and needs a second bit
#define XPRIVILEGE_VIDEO_MESSAGING_SEND                     250

// Profile
#define XPRIVILEGE_PROFILE_VIEWING                          249
#define XPRIVILEGE_PROFILE_VIEWING_FRIENDS_ONLY             248

// Viewing of User Created Content
#define XPRIVILEGE_USER_CREATED_CONTENT                     247
#define XPRIVILEGE_USER_CREATED_CONTENT_FRIENDS_ONLY        246

// Premium Content Purchases
#define XPRIVILEGE_PURCHASE_CONTENT                         245

// Presence
#define XPRIVILEGE_PRESENCE                                 244
#define XPRIVILEGE_PRESENCE_FRIENDS_ONLY                    243

// Xbox1 Live Access
#define XPRIVILEGE_XBOX1_LIVE_ACCESS                        242

// Cross platform gameplay (PCs <-> Consoles)
#define XPRIVILEGE_CROSS_PLATFORM_MULTIPLAYER               241

// Cross platform system communication (PCs <-> Consoles)
#define XPRIVILEGE_CROSS_PLATFORM_SYSTEM_COMMUNICATION      240

// Only users on consoles flagged for selective updates will have this
#define XPRIVILEGE_PREVIOUS_LIVE_PROTOCOLS                  239

// Player-to-player trading
#define XPRIVILEGE_TRADE_CONTENT                            238

// Ability to see and purchase music with explicit content
#define XPRIVILEGE_MUSIC_EXPLICIT_CONTENT                   237

// Ability to test beta Live features
#define XPRIVILEGE_TESTER_ACCESS                            236 // on (allow) | off (disallow)

// Video Communications
#define XPRIVILEGE_VIDEO_COMMUNICATIONS                         235
#define XPRIVILEGE_VIDEO_COMMUNICATIONS_FRIENDS_ONLY            234

// Discoverability - let XBL-Friends send me a WL-Buddy request
#define XPRIVILEGE_SHARE_WLID_WITH_FRIENDS                      233 // on (allow) | off (disallow)

// Discoverability - let WL-Buddies send me an XBL-Friend request
#define XPRIVILEGE_SHARE_GAMERTAG_WITH_BUDDIES                  232 // on (allow) | off (disallow)

#define XPRIVILEGE_METRO_ACCESS                                 231 // on (allow) | off (disallow)

#define XPRIVILEGE_SHARE_FRIENDS_LIST                           230 // on (allow) | off (disallow)
#define XPRIVILEGE_SHARE_FRIENDS_LIST_FRIENDS_ONLY              229 // on (allow) | off (disallow)

// Allow passport switching
#define XPRIVILEGE_PASSPORT_SWITCHING                           228 // on (allow) | off (disallow)

// Allow user to manage their payment instruments
#define XPRIVILEGE_BILLING_SWITCHING                            227 // on (allow) | off (disallow)

// Use of dedicated servers for multiplayer games (mainly PCs)
#define XPRIVILEGE_MULTIPLAYER_DEDICATED_SERVER                 226 // on (allow) | off (disallow)

// user has a child account and is eligible to graduate
#define XPRIVILEGE_USER_GRADUATION                              225 // on (allow) | off (disallow)

// access to Netflix app
#define XPRIVILEGE_PREMIUM_VIDEO                                224 // on (allow) | off (disallow)

// access to Xbox Live Primetime (Server-Backed Games)
#define XPRIVILEGE_PRIMETIME                                    223 // on (allow) | off (disallow)

// user can publish content to their console
#define XPRIVILEGE_CONTENT_AUTHOR                               222 // on (allow) | off (disallow)

// user can query user PII
#define XPRIVILEGE_PII_ACCESS                                   221 // on (allow) | off (disallow)

// user can change their social network discoverability
#define XPRIVILEGE_SOCIAL_NETWORKS                              220 // on (allow) | off (disallow)

// user has subscription title privilege
#define XPRIVILEGE_SUBSCRIPTION_TITLE                           219 // true | false

// user has subscription content privilege   
#define XPRIVILEGE_SUBSCRIPTION_CONTENT                         218 // true | false

// purchase privilege can be onbtained with pin
#define XPRIVILEGE_PURCHASE_CONTENT_REQUIRES_PIN                217 // true | false

// passport switching can be obtained with pin
#define XPRIVILEGE_PASSPORT_SWITCHING_REQUIRES_PIN              216 // true | false

// billing switching can be obtain with pin
#define XPRIVILEGE_BILLING_SWITCHING_REQUIRES_PIN               215 // true | false

// user is entitled to premium content
#define XPRIVILEGE_PREMIUM_CONTENT                              214 // true | false

// user is entitled to family subscription functionality (family center)
#define XPRIVILEGE_FAMILY                                       213 // true | false

// unsafe or family programming for the user.
#define XPRIVILEGE_UNSAFE_PROGRAMMING                           212 // on (regular programming) | off (family programming)

// user is allowed to upload content to external providers
#define XPRIVILEGE_SHARE_CONTENT                                211 // on (allow) | off (disallow)

// used by customer support personnel to override default behaviour
#define XPRIVILEGE_SUPPORT_OVERRIDE                             210 // on (allow) | off (disallow)

// user is allowed to save games in cloud storage
#define XPRIVILEGE_CLOUD_SAVED_GAMES                            209 // on (allow) | off (disallow)

#pragma pack(push, 1)

//
// Pre-pre-auth structure sent from client to server during AS request
//
typedef struct _XKERB_PA_XBOX_PPA
{
    FILETIME currentTime;
    BYTE ppa1[XONLINE_PPA_HASH_SIZE];
    BYTE sppa2[XONLINE_PPA_HASH_SIZE];
} XKERB_PA_XBOX_PPA, *PXKERB_PA_XBOX_PPA;

//
// Xbox echo preauth. We send this to the client, it sends it back to us. It is opaque to
// the client.
//
#define XONLINE_MAX_ECHO_PREAUTH_LENGTH     40

typedef struct _XKERB_PA_XBOX_ECHO
{
    union
    {
        struct
        {
            LARGE_INTEGER   liTimestamp;
            DWORD           dwIpAddr;
            BYTE            abRandomBits[3];
            BYTE            checksum;
        };
        BYTE abEncryptedData[16];
    };

    BYTE ComputeChecksum() const
    {
        DWORD ch = 0;
        for (DWORD i = 0; i < sizeof(abEncryptedData) - sizeof(checksum); i++)
        {
            ch += abEncryptedData[i];
        }
        return (BYTE)(ch % 256);
    }

} XKERB_PA_XBOX_ECHO, *PXKERB_PA_XBOX_ECHO;

C_ASSERT(sizeof(XKERB_PA_XBOX_ECHO) <= XONLINE_MAX_ECHO_PREAUTH_LENGTH);

//
// Xbox client version Pre-auth structure sent from client to server during all KDC requests
//
typedef struct _XKERB_PA_XBOX_CLIENT_VERSION
{
    BYTE abSignature[XONLINE_CLIENT_VERSION_SIGNATURE_SIZE];
    char acVersionString[XONLINE_MAX_CLIENT_VERSION_SIZE];
} XKERB_PA_XBOX_CLIENT_VERSION, *PXKERB_PA_XBOX_CLIENT_VERSION;

// The (hopefully) definitive Xenon version of service request preauth.
//
// pa-type is KRB5_PADATA_XENON_SERVICE_REQUEST2
typedef struct _XKERB_PA_XENON_SERVICE_REQUEST2
{
    //#define XONLINE_SERVICE_REQUEST_VERSION 4
    WORD                    wServiceRequestVersion;
    WORD                    wServiceRequestSize;
    XBOX_LIBRARY_VERSION    clientVersion;
    DWORD                   dwFlashVersion;
    DWORD                   dwTitleID;
    DWORD                   dwTitleVersion;
    DWORD                   dwTitleRegion;
    DWORD                   dwConsoleRegion;
    DWORD                   dwMediaID;
    WORD                    wLanguageID;
    WORD                    wAutoDiscoverServices;
    //
    // Specifies the qwUserIDs in the order that they should be in
    // the returned XKERB_PA_XENON_SERVICE_ADDRESS and XKERB_AD_XBOX.
    // The Xbox KDC will check that the qwUserIDs in this list
    // are all specified in the TGT.
    //
    ULONGLONG               qwUserID[XONLINE_MAX_LOGON_USERS];

    WORD                    wNumByteServices;
    WORD                    wNumDwordServices;
    BYTE                    bServiceID[XONLINE_XE_MAX_BYTE_SERVICEIDS];
    DWORD                   dwServiceID[XONLINE_MAX_DWORD_SERVICEIDS];
} XKERB_PA_XENON_SERVICE_REQUEST2, *PXKERB_PA_XENON_SERVICE_REQUEST2;

#define XONLINE_SERVICE_REQUEST2_MIN_VERSION    4
#define XONLINE_SERVICE_REQUEST2_MAX_VERSION    4


// Wrapper for flow tokens. May have value added later.
typedef struct _FLOKEN
{
    ULONGLONG   flowToken;

    BOOL IsValid() { return flowToken != 0; }

} FLOKEN;

// The xenon version of the service request rev'ed to use pin authentication
//
// pa-type is KRB5_PADATA_XENON_SERVICE_REQUEST3
#define XONLINE_XE_NUM_BYTES_FOR_BYTE_SERVICES_REQUEST (XONLINE_XE_MAX_BYTE_SERVICEIDS_2/8)
// This is a really lame define...
typedef struct _XKERB_PA_XENON_SERVICE_REQUEST3
{
    //#define XONLINE_SERVICE_REQUEST_VERSION 5
    WORD                    wServiceRequestVersion;
    XBOX_LIBRARY_VERSION    clientVersion;
    DWORD                   dwFlashVersion;
    DWORD                   dwTitleID;
    DWORD                   dwTitleVersion;
    DWORD                   dwTitleRegion;
    DWORD                   dwConsoleRegion;
    DWORD                   dwMediaID;
    WORD                    wLanguageID;
    WORD                    wAutoDiscoverServices;
    ULONGLONG               qwUserID[XONLINE_MAX_LOGON_USERS];
    BYTE                    bServiceIDBits[XONLINE_XE_NUM_BYTES_FOR_BYTE_SERVICES_REQUEST];          //one bit per service id, in order (128 total)
    DWORD                   dwServiceID[XONLINE_MAX_DWORD_SERVICEIDS];
    DWORD                   dwReservedForUserPINInTheFuture[XONLINE_MAX_LOGON_USERS];
    FLOKEN                  flowToken;
} XKERB_PA_XENON_SERVICE_REQUEST3, *PXKERB_PA_XENON_SERVICE_REQUEST3;

#define XONLINE_SERVICE_REQUEST3_MIN_VERSION              5
#define XONLINE_SERVICE_REQUEST3_ROAMING_PROFILES_VERSION 6
#define XONLINE_SERVICE_REQUEST3_MAX_VERSION              65535

typedef struct _XKERB_PA_XENON_SERVICE_RESULT
{
    DWORD       dwServiceID;
    WORD        wServicePort;
    BYTE        bResult;        // XENON_SERVICE_STATUS_*
} XKERB_PA_XENON_SERVICE_RESULT;

typedef struct _XKERB_PA_XENON_SINGLE_BYTE_SERVICE_RESULT
{
    BYTE        bServiceID;
    WORD        wServicePort;
    BYTE        bResult;        // XENON_SERVICE_STATUS_*
} XKERB_PA_XENON_SINGLE_BYTE_SERVICE_RESULT;

typedef struct _XKERB_PA_XENON_MAC_REQUEST
{
    BYTE   abEncSessionKey[256];        // RsaEncrypt(XmacsKey, SessionKey);
    UINT64 qwAuthtime;                  // Authtime
    BYTE   abSignAtSk[128];             // RsaSign(ConsoleXenonKey, qwAuthtime | Sha1(SessionKey))
    XE_CONSOLE_CERTIFICATE ConsoleCert; // Console certificate
} XKERB_PA_XENON_MAC_REQUEST;

//
// Some base service IDs (e.g. matchmaking, content download) may be
// remapped to an alternate title ID.
//
typedef struct _XKERB_PA_XBOX_SERVICE_ALTERNATE_TITLE_ID
{
    BYTE        bServiceID;
    DWORD       dwAltTitleID;
} XKERB_PA_XBOX_SERVICE_ALTERNATE_TITLE_ID;


// pa-type is KRB5_PADATA_XENON_SERVICE_ADDRESS2
typedef struct _XKERB_PA_XENON_SERVICE_ADDRESS2
{
    HRESULT     hr;
    HRESULT     hrUser[XONLINE_MAX_LOGON_USERS];
    // The high 16 bits of dwUserFlags should come from the UODB User Table.
    DWORD       dwUserFlags[XONLINE_MAX_LOGON_USERS];
    DWORD       dwBwLimit;
    IN_ADDR     siteIPAddress;
    DWORD       dwUserPrivileges[XONLINE_MAX_LOGON_USERS][XONLINE_NUM_PRIVILEGE_DWORDS];
    WORD        wNumServices;
    XKERB_PA_XENON_SINGLE_BYTE_SERVICE_RESULT byteServiceResult[XONLINE_XE_MAX_BYTE_SERVICEIDS];
    XKERB_PA_XENON_SERVICE_RESULT dwordServiceResult[XONLINE_MAX_DWORD_SERVICEIDS];
    DWORD       dwLiveTitleId;
    XKERB_PA_XBOX_SERVICE_ALTERNATE_TITLE_ID altLiveTitleIds[XONLINE_MAX_LIVE_ALTERNATE_TITLE_ID];
} XKERB_PA_XENON_SERVICE_ADDRESS2, *PXKERB_PA_XENON_SERVICE_ADDRESS2;

//
// New response supports flow tokens and 128 base services (soon).
//
// pa-type is KRB5_PADATA_XENON_SERVICE_ADDRESS3
// We now store byte services as a set of two-bit values, meaning a byte can store four of them.
#define XONLINE_XE_NUM_BYTES_FOR_BYTE_SERVICES_ADDRESS (XONLINE_XE_MAX_BYTE_SERVICEIDS_2/4)
typedef struct _XKERB_PA_XENON_SERVICE_ADDRESS3
{
    HRESULT     hr;
    HRESULT     hrUser[XONLINE_MAX_LOGON_USERS];
    DWORD       dwUserFlags[XONLINE_MAX_LOGON_USERS];
    IN_ADDR     siteIPAddress;
    DWORD       dwUserPrivileges[XONLINE_MAX_LOGON_USERS][XONLINE_NUM_USER_PRIVILEGES_DWORDS];  //96 bits of privileges per user
    DWORD       dwMachinePrivileges;
    BYTE        byteServiceResult[XONLINE_XE_NUM_BYTES_FOR_BYTE_SERVICES_ADDRESS];   //one two-bit-nibble per service id, in order (128 total)
    XKERB_PA_XENON_SERVICE_RESULT               dwordServiceResult[XONLINE_MAX_DWORD_SERVICEIDS];
    DWORD       dwLiveTitleId;
    XKERB_PA_XBOX_SERVICE_ALTERNATE_TITLE_ID    altLiveTitleIds[XONLINE_MAX_LIVE_ALTERNATE_TITLE_ID];
    FLOKEN   flowToken;
} XKERB_PA_XENON_SERVICE_ADDRESS3, *PXKERB_PA_XENON_SERVICE_ADDRESS3;

// pa-type is KRB5_PADATA_XENON_PPA
typedef struct _XKERB_PA_XENON_PPA
{
    BYTE         abConsoleCertHash[XONLINE_PPA_HASH_SIZE];
} XKERB_PA_XENON_PPA, *PXKERB_PA_XENON_PPA;

// pa-type is KRB5_PADATA_XENON_SERVICE_ADDRESS_FAILED
typedef struct _XKERB_PA_XENON_SERVICE_ADDRESS_FAILED
{
    HRESULT      hrConsole;
    HRESULT      hrUser[XONLINE_MAX_LOGON_USERS];
    FILETIME     ftConsoleBanExpireTime;
    FILETIME     ftUserBanExpireTime[XONLINE_MAX_LOGON_USERS];
} XKERB_PA_XENON_SERVICE_ADDRESS_FAILED, *PXKERB_PA_XENON_SERVICE_ADDRESS_FAILED;

// pa-type is KRB5_PADATA_XENON_MAC_REQUEST2          
typedef struct _XKERB_PA_XENON_MAC_REQUEST2
{
    BYTE   abEncSessionKey[256];                                  // RsaEncrypt(XmacsKey, SessionKey);
    UINT64 qwAuthtime;                                            // Authtime
    BYTE   abSerialNum[XONLINE_MAX_CONSOLE_SERIAL_NUMBER_LENGTH]; // SerialNumber
    BYTE   abSignAtSk[128];                                       // RsaSign(ConsoleXenonKey, qwAuthtime | SerialNumber | Sha1(SessionKey))
    XE_CONSOLE_CERTIFICATE ConsoleCert;                           // Console certificate
} XKERB_PA_XENON_MAC_REQUEST2;

//
// Pre-auth structure sent back from MACS server
// for newly created machine account
// Encrypted with online key
//
typedef struct _XKERB_PA_XBOX_ACCOUNT_CREATION
{
    ULONGLONG qwUserID;
    CHAR gamertag[XONLINE_GAMERTAG_SIZE];
    CHAR domain[XONLINE_USERDOMAIN_SIZE];
    CHAR kerberosRealm[XONLINE_KERBEROSREALM_SIZE];
    BYTE key[XONLINE_KEY_LENGTH];
} XKERB_PA_XBOX_ACCOUNT_CREATION, *PXKERB_PA_XBOX_ACCOUNT_CREATION;

#define KERB_AUTH_DATA_XBOX     200
#define KERB_AUTH_DATA_XENON    300
#define KERB_AUTH_DATA_XENON2   400

//
// auth-data structure (version 2)
//
typedef struct _XKERB_AD_XBOX2
{
    #define XONLINE_AUTHDATA_VERSION 2
    WORD                     wAuthDataVersion;
    WORD                     wAuthDataSize;
    XBOX_LIBRARY_VERSION     clientVersion;
    DWORD                    dwTitleID;
    DWORD                    dwTitleVersion;
    DWORD                    dwTitleRegion;
    ULONGLONG                qwXboxID;
    // The high 16 bits of dwUserFlags should come from the UODB User Table.
    XUID                     users[XONLINE_MAX_LOGON_USERS];
    DWORD                    dwNumServices;
    DWORD                    dwServiceID[XONLINE_MAX_NUMBER_SERVICE_PER_TICKET];
    FLOAT                    afltTrustFactor[XONLINE_MAX_LOGON_USERS];
    DWORD                    dwAltTitleID[XONLINE_MAX_ALTERNATE_TITLE_ID];
    BYTE                     abKey[XONLINE_KEY_LENGTH];
} XKERB_AD_XBOX2, *PXKERB_AD_XBOX2;

typedef struct _XKERB_AD_XBOX_WITH_SIGNATURE2
{
    BYTE                     ServerSignature[XONLINE_KEY_LENGTH];
    XKERB_AD_XBOX2           authData;
} XKERB_AD_XBOX_WITH_SIGNATURE2, *PXKERB_AD_XBOX_WITH_SIGNATURE2;

//
// Xenon auth-data structure (version 3)
//
#define XONLINE_AUTHDATA_FLAGS_ISXENON           0x01   // Legacy
#define XONLINE_AUTHDATA_FLAGS_ISXENONBACKCOMPAT 0x02   // Xbox 360 in back-compat mode
#define XONLINE_AUTHDATA_FLAGS_ISDEVKIT          0x04   // Xbox 360 devkit (console cert contains CONSOLE_CERTIFICATE_TYPE_DEVKIT flag)
#define XONLINE_AUTHDATA_FLAGS_ISTESTKIT         0x08   // Xbox 360 testkit (console cert contains CONSOLE_CERTIFICATE_TYPE_TESTKIT flag)
#define XONLINE_AUTHDATA_FLAGS_ISBETAMACHINE     0x10   // Machine marked for beta (t_machines.i_beta_title_id != 0)
#define XONLINE_AUTHDATA_FLAGS_ISLIMITEDMACHINE  0x20   // Limited machine account (currently only used for PC's)

typedef struct _XKERB_AD_XENON
{
    #define XONLINE_XENON_AUTHDATA_VERSION 3
    WORD                     wAuthDataVersion;
    WORD                     wAuthDataSize;
    XBOX_LIBRARY_VERSION     clientVersion;
    DWORD                    dwTitleID;
    DWORD                    dwTitleVersion;
    DWORD                    dwTitleRegion;
    DWORD                    dwConsoleRegion;
    DWORD                    dwMediaID;
    WORD                     wLanguageID;
    DWORD                    dwAuthDataFlags;
    WORD                     wNumPrivileges;
    DWORD                    dwPrivileges[XONLINE_NUM_PRIVILEGE_DWORDS];

    ULONGLONG                qwXboxID;
    // The high 16 bits of dwUserFlags should come from the UODB User Table.
    XUID                     users[XONLINE_MAX_LOGON_USERS];
    FLOAT                    afltTrustFactor[XONLINE_MAX_LOGON_USERS];
    WORD                     wNumDwordServices;
    DWORD                    dwServiceID[XONLINE_MAX_DWORD_SERVICEIDS];
    DWORD                    dwAltTitleID[XONLINE_MAX_ALTERNATE_TITLE_ID];
    BYTE                     abKey[XONLINE_KEY_LENGTH];
} XKERB_AD_XENON, *PXKERB_AD_XENON;

typedef struct _XKERB_AD_XENON_WITH_SIGNATURE
{
    BYTE                     ServerSignature[XONLINE_KEY_LENGTH];
    XKERB_AD_XENON           authData;
} XKERB_AD_XENON_WITH_SIGNATURE, *PXKERB_AD_XENON_WITH_SIGNATURE;

//
// Xenon2  auth-data structure
//
// Note that this structure is exactly 256 bytes in size.
//
typedef struct _XKERB_AD_XENON2
{
    #define XONLINE_XENON2_AUTHDATA_VERSION 4
    WORD                     wAuthDataVersion;
    WORD                     wAuthDataSize;
    XBOX_LIBRARY_VERSION     clientVersion;
    DWORD                    dwAuthDataFlags;
    ULONGLONG                qwXboxID;
    FLOAT                    fltConsoleTrustFactor;
    DWORD                    dwTitleID;
    DWORD                    dwTitleVersion;
    DWORD                    dwTitleRegion;
    DWORD                    dwConsoleRegion;
    DWORD                    dwMediaID;
    WORD                     wLanguageID;
    WORD                     wNumExtendedServices;
    DWORD                    dwExtendedServices[XONLINE_MAX_DWORD_SERVICEIDS]; // This is *not* a bitmask of services
    XUID                     users[XONLINE_MAX_LOGON_USERS];
    FLOAT                    afltTrustFactor[XONLINE_MAX_LOGON_USERS];
    DWORD                    dwBaseServices[XONLINE_NUM_BASE_SERVICES_DWORDS];                              // This is a bitmask of services
    DWORD                    dwMachinePrivileges[XONLINE_NUM_MACHINE_PRIVILEGES_DWORDS];                    // This is a bitmask of privileges
    DWORD                    dwUserPrivileges[XONLINE_MAX_LOGON_USERS][XONLINE_NUM_USER_PRIVILEGES_DWORDS]; // This is a bitmask of privileges
    DWORD                    dwAltTitleID[XONLINE_MAX_ALTERNATE_TITLE_ID];
    FLOKEN                   flowToken;
    BYTE                     abReserved[16];  // 24 - sizeof(flowToken)
    BYTE                     abKey[XONLINE_KEY_LENGTH];
} XKERB_AD_XENON2, *PXKERB_AD_XENON2;

// Corresponds with comment above, though this is a totally arbitrary decision.
C_ASSERT(sizeof(XKERB_AD_XENON2) == 256);

typedef struct _XKERB_AD_XENON2_WITH_SIGNATURE
{
    BYTE                     ServerSignature[XONLINE_KEY_LENGTH];
    XKERB_AD_XENON2          authData;
} XKERB_AD_XENON_WITH_SIGNATURE2, *PXKERB_AD_XENON_WITH_SIGNATURE2;

// Specifies the user trust relationship with the console
typedef enum {
    XONLINE_USER_MACHINE_TRUST_LEVEL_UNKNOWN_MACHINE = -2,
    XONLINE_USER_MACHINE_TRUST_LEVEL_NOT_TRUSTED = 0, 
    XONLINE_USER_MACHINE_TRUST_LEVEL_TRUSTED = 1,
} XONLINE_USER_MACHINE_TRUST_LEVEL;

#pragma pack(pop)

// ---------------------------------------------------------------------------------------
// XB/SG/Server shared definitions
// ---------------------------------------------------------------------------------------

#ifdef __cplusplus

#include <pshpack1.h>

struct CQVal
{
    // Definitions -----------------------------------------------------------------------

    #define QVAL_QFLAGS                         QVAL(0, 1)  // Payload is dwQFlags
    #define QVAL_NEW_GAME_INVITE                QVAL(2, 0)  // Boolean (no extra data)
    #define QVAL_NEW_MSG_IDS                    QVAL(3, 3)  // 3 DWORDs of the last 3 message IDs that arrived
    #define QVAL_NEW_MSG_DATA                   QVAL(7, 3)  // 3 DWORDs of data for the last 3 messages that arrived
    #define QVAL_MSG_DELETED                    QVAL(11,3)  // 3 DWORDs of the last 3 messages deleted
    #define QVAL_MAX                            QVAL_MSG_DELETED
    #define QVAL_COUNT                          QVAL_INDEX_NEXT(QVAL_MAX)

    #define QVAL(idx, size)                     (((idx) << QVAL_INDEX_SHIFT) | (size))
    #define QVAL_INDEX(qval)                    (((qval) & QVAL_INDEX_MASK) >> QVAL_INDEX_SHIFT)
    #define QVAL_DSIZE(qval)                    (((qval) & QVAL_DSIZE_MASK))
    #define QVAL_INDEX_NEXT(qval)               (QVAL_INDEX(qval) + 1 + QVAL_DSIZE(qval))
    #define QVAL_SEQ(qval)                      (((qval) & QVAL_SEQ_MASK) >> QVAL_SEQ_SHIFT)

    #define QVAL_DSIZE_MASK     0x00000003      // Payload size in DWORDs
    #define QVAL_INDEX_MASK     0x0000007C      // Index of this value in vector of CQVal
    #define QVAL_BOOL_MASK      0x00000080      // Boolean value (for when there is no payload)
    #define QVAL_SEQ_MASK       0xFFFFFF00      // Sequence number associated with value

    #define QVAL_INDEX_SHIFT    2               // How far left to shift index
    #define QVAL_SEQ_SHIFT      8               // How far left to shift sequence number

    // Data ------------------------------------------------------------------------------

    DWORD           _dw;                            // Sequence | Bool | Index | Size

};


struct CAuthData2 : public XKERB_AD_XBOX2
{
    UINT            GetCb()             { return(wAuthDataSize); }
    void            SetCb(UINT cb)      { wAuthDataSize = (WORD)cb; }
};


struct CAuthData3 : public XKERB_AD_XENON
{
    UINT            GetCb()             { return(wAuthDataSize); }
    void            SetCb(UINT cb)      { wAuthDataSize = (WORD)cb; }
    BOOL            IsSvcAuthorized(DWORD dwSvcId)
    {
        if( 0 == dwSvcId )
        {
            return FALSE;
        }
        else if( dwSvcId < 32 )
        {
            return dwPrivileges[ 0 ] & ( 1 << dwSvcId );
        }
        else
        {
            for( DWORD iSvc = 0; iSvc < wNumDwordServices; iSvc++ )
            {
                if( dwSvcId == dwServiceID[ iSvc ] )
                {
                    return TRUE;
                }
            }
            return FALSE;
        }
    }

    // Returns the platform type associated with the authdata
    BYTE GetPlatform()
    {
        if(IS_XBOX_MACHINE_PUID(this->qwXboxID) ||
           (this->dwAuthDataFlags & XONLINE_AUTHDATA_FLAGS_ISXENONBACKCOMPAT))
        {
            return XPLT_XBOX1;
        }
        else if(IS_XENON_MACHINE_PUID(this->qwXboxID))
        {
            return XPLT_XBOX360;
        }
        else if(IS_PC_MACHINE_PUID(this->qwXboxID))
        {
            return XPLT_PC;
        }
        else if(IS_PC_MOBILE_PUID(this->qwXboxID))
        {
            return XPLT_MOBILE;
        }
        else
        {
            return 0;
        }
    }

    // Returns the client version as a DWORD
    DWORD GetClientVersion()
    {
        return CLIENTVERSION_TO_DWORD(clientVersion);
    }

    DWORD GetNumUsers()
    {
        DWORD c = 0;
        c += (users[0].qwUserID == 0) ? 0 : 1;
        c += (users[1].qwUserID == 0) ? 0 : 1;
        c += (users[2].qwUserID == 0) ? 0 : 1;
        c += (users[3].qwUserID == 0) ? 0 : 1;
        return c;
    }

};

struct CAuthData4 : public XKERB_AD_XENON2
{
    UINT            GetCb()             { return(wAuthDataSize); }
    void            SetCb(UINT cb)      { wAuthDataSize = (WORD)cb; }
    BOOL            IsSvcAuthorized(DWORD dwSvcId)
    {
        if( 0 == dwSvcId )
        {
            return FALSE;
        }
        else if( dwSvcId < 32 )
        {
            return dwBaseServices[ 0 ] & ( 1 << dwSvcId );
        }
        else
        {
            for( DWORD iSvc = 0; iSvc < wNumExtendedServices; iSvc++ )
            {
                if( dwSvcId == dwExtendedServices[ iSvc ] )
                {
                    return TRUE;
                }
            }
            return FALSE;
        }
    }

    // Returns the platform type associated with the authdata
    BYTE GetPlatform()
    {
        if(IS_XBOX_MACHINE_PUID(this->qwXboxID) ||
           (this->dwAuthDataFlags & XONLINE_AUTHDATA_FLAGS_ISXENONBACKCOMPAT))
        {
            return XPLT_XBOX1;
        }
        else if(IS_XENON_MACHINE_PUID(this->qwXboxID))
        {
            return XPLT_XBOX360;
        }
        else if(IS_PC_MACHINE_PUID(this->qwXboxID))
        {
            return XPLT_PC;
        }
        else if(IS_PC_MOBILE_PUID(this->qwXboxID))
        {
            return XPLT_MOBILE;
        }
        else
        {
            return 0;
        }
    }

    // Returns the client version as a DWORD
    DWORD GetClientVersion()
    {
        return CLIENTVERSION_TO_DWORD(clientVersion);
    }

    DWORD GetNumUsers()
    {
        DWORD c = 0;
        c += (users[0].qwUserID == 0) ? 0 : 1;
        c += (users[1].qwUserID == 0) ? 0 : 1;
        c += (users[2].qwUserID == 0) ? 0 : 1;
        c += (users[3].qwUserID == 0) ? 0 : 1;
        return c;
    }
};

struct CKeyExHdr
{
    // Definitions (0x58 is 'X') ---------------------------------------------------------

    #define KEYEX_VERSION           0x0000  // Current KeyEx version

    #define KEYEX_TYPE_XBTOXB_INIT  0x5800  // CKeyExXbToXb | DH_GX | HMAC_SHA
    #define KEYEX_TYPE_XBTOXB_RESP  0x5801  // CKeyExXbToXb | DH_GX | HMAC_SHA
    #define KEYEX_TYPE_XBTOSG_INIT  0x5802  // CKeyExXbToSgInit | DH_GX | APREQ
    #define KEYEX_TYPE_SGTOXB_RESP  0x5803  // CKeyExSgToXbResp | DH_GX | APREP
    #define KEYEX_TYPE_NATOPEN_INIT 0x5804  // CKeyExNatOpen
    #define KEYEX_TYPE_NATOPEN_RESP 0x5805  // CKeyExNatOpen
    #define KEYEX_TYPE_QOS_INIT     0x5806  // CKeyExQosInit
    #define KEYEX_TYPE_QOS_RESP     0x5807  // CKeyExQosResp
    #define KEYEX_TYPE_XBTOTS_INIT  0x5808  // CKeyExXbToTs | APREQ
    #define KEYEX_TYPE_TSTOXB_RESP  0x5809  // CKeyExTsToXb | APREP

    #define KEYEX_TYPE_DH_GX        0x5880  // diffie-hellman g^X (or g^Y)
    #define KEYEX_TYPE_HMAC_SHA     0x5881  // HMAC-SHA-1 digest (XbToXb)
    #define KEYEX_TYPE_KERB_APREQ   0x5882  // CKeyExKerbApReq (XbToSg)
    #define KEYEX_TYPE_KERB_APREP   0x5883  // CKeyExKerbApRep (SgToXb)
    #define KEYEX_TYPE_NULL_APREQ   0x5884  // CKeyExNullApReq (XbToSg; insecure; test only)
    #define KEYEX_TYPE_NULL_APREP   0x5885  // CKeyExNullApRep (SgToXb; insecure; test only)
    #define KEYEX_TYPE_PADDING      0x5886  // random padding to make packet larger
    #define KEYEX_TYPE_SGTOXB_CHAL  0x5887  // CKeyExSgToXbChal

    // Data --------------------------------------------------------------------------

    WORD            _wType;             // See KEYEX_TYPE_* above
    WORD            _cbEnt;             // Size of this entry (including header)
};

struct CKeyExXbToSgInit : public CKeyExHdr
{
    // Definitions -----------------------------------------------------------------------

    #define XSIF_CONNECTION_SERVICE     0x0001  // Initiator requests connection service

    #define KEYEX_USER_GUEST_MASK         0x1F
    #define KEYEX_USER_PERMUTE_MASK       0x20
    #define KEYEX_USER_PERMUTATION_SHIFT     6

    // Data ------------------------------------------------------------------------------

    WORD            _wVersion;                  // KEYEX_VERSION
    WORD            _wFlags;                    // See XSIF_* above
    DWORD           _dwSpiInit;                 // SPI of the initiator
    BYTE            _abNonceInit[8];            // Nonce of the initiator
    DWORD           _dwUserPerm;                // Permutation and guest bits for all 4 users
};

struct CKeyExSgToXbResp : public CKeyExHdr
{
    // Definitions -----------------------------------------------------------------------

    #define SXRF_ENCRYPT_DES            0x0001  // SG wants DES encryption
    #define SXRF_ENCRYPT_3DES           0x0002  // SG wants 3DES encryption
    #define SXRF_ENCRYPT_AES            0x0004  // SG wants AES encryption
    #define SXRF_ENCRYPT_NULL           0x0008  // SG wants no encryption

    // Data ------------------------------------------------------------------------------

    WORD            _wVersion;                  // KEYEX_VERSION
    WORD            _wFlags;                    // See SXRF_* above
    DWORD           _dwSpiInit;                 // SPI of the initiator
    DWORD           _dwSpiResp;                 // SPI of the responder
    BYTE            _abNonceInit[8];            // Nonce of the initiator
    BYTE            _abNonceResp[8];            // Nonce of the responder

    // Note that everything from here down must be a multiple of 16 bytes and is encrypted
    // using the negotiated 3DES key and _abNonceResp as the IV.

    SGADDR          _sgaddrInit;                // SGADDR assigned to the initiator
    IN_ADDR         _inaInit;                   // IP address of initiator (as seen by SG)
    WORD            _wPortInit;                 // IP port of initiator (as seen by SG)
    WORD            _wXbToSgTimeoutInSecs;      // Secs of no inbound data/pulse before disconnecting
    WORD            _wXbToSgPulseTimeoutInSecs; // Secs of no outbound data/pulse before sending SECMSG_TYPE_XBTOSG_PULSE
    WORD            _wPadZero;                  // To make the encrypted area a multiple of 16 bytes
};

struct CKeyExXbToTsInit : public CKeyExHdr
{
    WORD            _wVersion;                  // KEYEX_VERSION
    WORD            _wFlags;                    // See XSIF_* above
    XNKID           _xnkid;                     // key identifier of key-exchange-key
    DWORD           _dwSpiInit;                 // SPI of the initiator
    BYTE            _abNonceInit[8];            // Nonce of the initiator
    DWORD           _dwUserPerm;                // Permutation and guest bits for all 4 users
};

struct CKeyExTsToXbResp : public CKeyExHdr
{
    WORD            _wVersion;                  // KEYEX_VERSION
    WORD            _wFlags;                    // See SXRF_* above
    DWORD           _dwSpiInit;                 // SPI of the initiator
    DWORD           _dwSpiResp;                 // SPI of the responder
    BYTE            _abNonceInit[8];            // Nonce of the initiator
    BYTE            _abNonceResp[8];            // Nonce of the responder
    WORD            _wXbToTsTimeoutInSecs;      // Secs of no inbound data/pulse before disconnecting
    WORD            _wXbToTsPulseTimeoutInSecs; // Secs of no outbound data/pulse before sending SECMSG_TYPE_PULSE

};

struct CKeyExKerbApReq : public CKeyExHdr
{
    // Definitions -----------------------------------------------------------------------

    #define CBKERBAPREQ            1300         // Maximum size of Kerberos Ap request

    // Data ------------------------------------------------------------------------------

    BYTE            _ab[CBKERBAPREQ];           // Kerberos AP request
};

struct CKeyExKerbApRep : public CKeyExHdr
{
    // Definitions -----------------------------------------------------------------------

    #define CBKERBAPREP             800         // Maximum size of Kerberos Ap reply

    // Data ------------------------------------------------------------------------------

    BYTE            _ab[CBKERBAPREP];           // Kerberos AP reply
};

// Used for SG testing
struct CKeyExNullApReq : public CKeyExHdr
{
    BYTE            _abSha[20];                 // SHA of the rest of key-exchange message
    LARGE_INTEGER   _liTime;                    // Authenticator time of client
    CAuthData3      _AuthData;                  // AuthData of client
};

// Used for SG testing
struct CKeyExNullApRep : public CKeyExHdr
{
    BYTE            _abSha[20];                 // SHA of the rest of key-exchange message
};

struct CKeyExSgToXbChal : public CKeyExHdr
{
    DWORD           _dwDvdBlock;                // DVD block to read
    WORD            _ibDvdHash;                 // Offset in block to start hashing
    WORD            _ibDvdCopy;                 // Offset in block to start copying
    BYTE            _abParams[16];              // Challenge parameters
    BYTE            _abPkSig[256];              // Digest of the rest of this entry

    // The rest of this entry is filled with challenge code that needs to be run
    // on the challenged xbox.  The result of running the code will be to modify
    // the 256 bytes immediately preceeding it (where the _abPkSig is above).
    // The size of the entry must be a multiple of 8 bytes because it is encrypted
    // during transport.
};

struct CSecMsgHdr
{
    // Definitions (0x53 is 'S') ---------------------------------------------------------

    #define SECMSG_TYPE_DELETE              0x5300  // CSecMsgDelete
    #define SECMSG_TYPE_PULSE               0x5301  // CSecMsgPulse
    #define SECMSG_TYPE_XBTOSG_PULSE        0x5302  // CSecMsgXbToSgPulse
    #define SECMSG_TYPE_SGTOXB_PULSE        0x5303  // CSecMsgSgToXbPulse (Obsolete)
    #define SECMSG_TYPE_XBTOXB_FORWARD      0x5304  // CSecMsgXbToXbForward
    #define SECMSG_TYPE_CHANGE_USERS_REQ    0x5305  // CSecMsgChangeUsersReq
    #define SECMSG_TYPE_CHANGE_USERS_REP    0x5306  // CSecMsgChangeUsersRep
    #define SECMSG_TYPE_XBTOSG_QOS_INIT     0x5307  // CSecMsgXbToSgQosInit
    #define SECMSG_TYPE_SGTOXB_QOS_RESP     0x5308  // CSecMsgSgToXbQosResp
    #define SECMSG_TYPE_SGTOXB_PULSE_2      0x5309  // CSecMsgSgToXbPulse
    #define SECMSG_TYPE_XBTOSG_CHALRESP     0x530A  // CSecMsgXbToSgChalResp
    #define SECMSG_TYPE_XBTOSG_NATDET_REQ   0x530B  // No payload
    #define SECMSG_TYPE_SGTOXB_NATDET_REP   0x530C  // No payload
    #define SECMSG_TYPE_CHANGE_USERS_NULL   0x530D  // CSecMsgChangeUsersReq; insecure; test only
    #define SECMSG_TYPE_SGTOXB_CHAL         0x530E  // CSecMsgSgToXbChal
    #define SECMSG_TYPE_XBTOSG_CHALRESP_2   0x530F  // CSecMsgXbToSgChalResp2
    #define SECMSG_TYPE_XBTOSG_CHAL_ACK     0x5310  // CSecMsgXbToSgChalAck
    #define SECMSG_TYPE_SGTOXB_CHALRESP_ACK 0x5311  // CSecMsgSgToXbChalRespAck
    #define SECMSG_TYPE_XBTOXB_FORWARD2     0x5312  // CSecMsgXbToXbForward2
    #define SECMSG_TYPE_XBTOSG_CHALRESP_3   0x5313  // CSecMsgXbToSgChalResp3 


    // Data ------------------------------------------------------------------------------

    WORD            _wType;                     // See SECMSG_TYPE_* above
    WORD            _cbEnt;                     // Size of this entry (including header)
};

struct CSecMsgDelete : public CSecMsgHdr
{
    // Definitions -----------------------------------------------------------------------

    #define SECMSG_DELETE_SHUTDOWN      0x0000  // Client is shutting down or logging off
    #define SECMSG_DELETE_UNREGISTER    0x0001  // Client unregistered key
    #define SECMSG_DELETE_KICK          0x0002  // Client has been kicked for duplicate logon
    #define SECMSG_DELETE_QOS           0x0003  // Client finished Qos lookup
    #define SECMSG_DELETE_KILL          0x0004  // Server is terminating the session

    // Data ------------------------------------------------------------------------------

    DWORD           _dwReason;                  // See SECMSG_DELETE_* above

};

struct CSecMsgPulse : public CSecMsgHdr
{
    // No additional data members
};

struct CSecMsgXbToSgPulse : public CSecMsgHdr
{
    // Definitions -----------------------------------------------------------------------

    #define XBPULSE_STATE_CHANGE        0x01    // dwUserState changed
    #define XBPULSE_XNKID_CHANGE        0x02    // xnkidSession changed
    #define XBPULSE_TDATA_CHANGE        0x04    // abTitleData changed
    #define XBPULSE_TITLE_CHANGE        0x08    // dwTitleId changed

    // Data ------------------------------------------------------------------------------

    DWORD           _dwSeqAck;                  // Acknowledgement sequence number

    // The rest of this entry is filled with a padded series of changes.
    //
    // Byte 0    - change type
    // Byte 1-8  - user PUID
    //
    // Type XBPULSE_STATE_CHANGE:
    // Byte 9-12 - new state
    //
    // Type XBPULSE_XNKID_CHANGE:
    // Byte 9-16 - new XNKID
    //
    // Type XBPULSE_TDATA_CHANGE:
    // Byte 9    - size in bytes of title data
    // Byte 10-x - new title data
    //
    // Type XBPULSE_TITLE_CHANGE:
    // Byte 9-12 - new title ID
};

struct CSecMsgSgToXbPulse : public CSecMsgHdr
{
    DWORD           _dwSeqAck;                  // Acknowledgement sequence number

    // The rest of this entry contains a series of _qwUserId / CQVal-list pairs.
    // The end of the CQVal list specified by a zero DWORD or the end of this
    // entry, whichever comes first.
};

struct CSecMsgXbToXbForward : public CSecMsgHdr
{
    SGADDR          _sgaddr;                    // SGADDR of the target client

    // The rest of this entry contains the actual message being forwarded.
};

struct CSecMsgXbToXbForward2 : public CSecMsgHdr
{
    SGADDR          _sgaSender;              // SGADDR of the sender client
    SGADDR          _sgaTarget;              // SGADDR of the target client

    // The rest of this entry contains the actual message being forwarded.
};

struct CSecMsgChangeUsersReq : public CSecMsgHdr
{
    DWORD           _dwUserPerm;                // Permutation and guest bits for all 4 users
    LARGE_INTEGER   _liTime;                    // Kerberos time of AP request

    // The rest of this entry contains the Kerberos AP request.
};

struct CSecMsgChangeUsersRep : public CSecMsgHdr
{
    LARGE_INTEGER   _liTime;                    // Kerberos time of corresponding request
};

struct CSecMsgXbToSgQosInit : public CSecMsgHdr
{
    BYTE            _abNonce[8];        // Nonce assigned by the initiator
    WORD            _wQosIdx;           // Index assigned by the initiator
    BYTE            _bPktIdx;           // Packet sequence number
    BYTE            _bFlags;            // See QPF_* below
};

struct CSecMsgSgToXbQosResp : public CSecMsgHdr
{
    BYTE            _abNonce[8];        // Nonce assigned by the initiator
    WORD            _wQosIdx;           // Index assigned by the initiator
    BYTE            _bPktIdx;           // Packet sequence number
    BYTE            _bFlags;            // See QPF_* below
    DWORD           _dwusRtt;           // Time between recv of xmit of corresponding pkt in pair
    DWORD           _dwusGap;           // Time between recv of pkt1 and pkt2 (less traffic)

    // The rest of this entry contains the Qos data (if QPF_DATA_REP)
};

#define QPF_PAIR_TWO            0x01    // This is the second packet of the pair
#define QPF_DATA_REQ            0x02    // This is a Qos data request only
#define QPF_DATA_REP            0x04    // This ia a Qos data reply only
#define QPF_DATA_NONE           0x08    // The host has no Qos data (sent in probe response)
#define QPF_DISABLED            0x10    // This host has disabled its Qos listener

struct CSecMsgXbToSgChalResp : public CSecMsgHdr
{
    BYTE            _abDvdHash[20];             // Hash of part of DVD block
    BYTE            _abDvdCopy[20];             // Copy of part of DVD block
    BYTE            _abExecute[256];            // Result of executing the challenge code
};

struct CSecMsgSgToXbChal : public CSecMsgHdr
{
    #define SECMSG_CHALLENGE_FLAG_TYPE      0x000000001 // 0 => HV, 1 => SV
    #define SECMSG_CHALLENGE_FLAG_SIZE      0x000000002 // 0 => Small, 1 => Large

    DWORD           _dwChallengeNonce;          // Challenge ID
    DWORD           _dwChallengeFlags;          // information about the challenge
    BYTE            _abParams[16];              // Parameter for the challenge
    BYTE            _abPkSig[256];              // Digest of the rest of this entry

    // The rest of this entry is filled with challenge code that needs to be run
    // on the challenged xenon. The size of the entry must be a multiple of 8
    // bytes because it is encrypted during transport.
};

struct CSecMsgXbToSgChalResp2 : public CSecMsgHdr
{
    DWORD           _dwChallengeNonce;          // Challenge ID
    BYTE            _abExecute[1024];           // Answer from the client
};

struct CSecMsgXbToSgChalResp3 : public CSecMsgHdr
{
    BYTE            _abExecute[1024];           // Answer from the client
};

struct CSecMsgXbToSgChalAck : public CSecMsgHdr
{
    DWORD           _dwChallengeNonce;          // CHallenge ID
};

struct CSecMsgSgToXbChalRespAck : public CSecMsgHdr
{
    DWORD           _dwChallengeNonce;          // Challenge ID
};

struct CSgMsgHdr
{
    // Definitions (0x47 is 'G') ---------------------------------------------------------
    #define SGMSG_TYPE_KICK_REQ         0x4705  // CSgMsgKickReq
    #define SGMSG_TYPE_KICK_REP         0x4706  // CSgMsgKickRep
    #define SGMSG_TYPE_XBTOXB_FORWARD   0x470A  // CSgMsgXbToXbForward
    #define SGMSG_TYPE_SET_QVALS_LAZY   0x470B  // CSgMsgSetQValsReq
    #define SGMSG_TYPE_SET_QVALS_PUSH   0x470C  // CSgMsgSetQValsReq
    #define SGMSG_TYPE_SET_QVALS_REP    0x470D  // CSgMsgSetQValsRep
    #define SGMSG_TYPE_SPIDATA_REQ      0x4710  // CSgMsgSpiReq
    #define SGMSG_TYPE_SPIDATA_REP      0x4711  // CSgMsgSpiRep
    #define SGMSG_TYPE_NOTIFY_CLI_DEL   0x4712  // CSgMsgNotifyCliDelete
    #define SGMSG_TYPE_NOTIFY_CLI_UPD   0x4713  // CSgMsgNotifyCliUpdate
    #define SGMSG_TYPE_NOTIFY_CLI_TCHG  0x4714  // CSgMsgNotifyCliTitleChange
    #define SGMSG_TYPE_XBTOXB_FORWARD2  0x4715  // CSgMsgXbToXbForward2
    #define SGMSG_TYPE_SPIDATA_REQ2     0x4716  // CSgMsgSpiReq2
    #define SGMSG_TYPE_NOTIFY_CLI_UCHG  0x4717  // CSgMsgNotifyCliUserChange
    #define SGMSG_TYPE_NOTIFY_SPI_UPD   0x4718  // CSgMsgNotifySpiUpdate

    #define SGMSG_TYPE_SPIDATA          0x4782  // CSgMsgSpiData in the payload
    #define SGMSG_TYPE_AUTHDATA         0x4783  // CAuthData3 in the payload

    // Data --------------------------------------------------------------------------

    WORD            _wType;                     // See SGMSG_TYPE_* above
    WORD            _cbEnt;                     // Size of this entry (including header)
};

struct CSgMsgSpiData : public CSgMsgHdr
{
    WORD            _ipportI;                   // IP port of the client on the Internet
    IN_ADDR         _ipaI;                      // IP address of the client on the Internet
    SGADDR          _sgaddr;                    // SGADDR of the client
    WORD            _wVersionKeyEx;             // KeyEx version of the client
    WORD            _wFlagsKeyEx;               // Flags sent in KeyEx initiator
    LARGE_INTEGER   _liNonce;                   // A random nonce associated with this session
    LARGE_INTEGER   _liTimeInit;                // FILETIME marking session initiation
    BOOL            _fCs;                       // TRUE if SG is providing connection services
};

struct CSgMsgSpiReq : public CSgMsgHdr
{
    DWORD           _dwReqNum;                  // Request number from requester
    IN_ADDR         _ipaZ;                      // IP address of the client on the DMZ
    WORD            _ipportZ;                   // IP port of the client on the DMZ
};

struct CSgMsgSpiReq2 : public CSgMsgHdr
{
    DWORD           _dwReqNum;                  // Request number from requester
    IN_ADDR         _ipaZ;                      // IP address of the client on the DMZ
    WORD            _ipportZ;                   // IP port of the client on the DMZ
    WORD            _wAuthDataVersion;          // Maximum supported authdata version
};

struct CSgMsgSpiRep : public CSgMsgHdr
{
    // Definitions -----------------------------------------------------------------------

    // Note: Get rid of the CAuthData3 version after the Berlin Release
    #define CBSGSPIREP3MSG  (sizeof(CSgMsgSpiRep)+sizeof(CSgMsgSpiData)+sizeof(CSgMsgHdr)+sizeof(CAuthData3))
    #define CBSGSPIREP4MSG  (sizeof(CSgMsgSpiRep)+sizeof(CSgMsgSpiData)+sizeof(CSgMsgHdr)+sizeof(CAuthData4))
    #define CBSGSPIREPMSG   (max(CBSGSPIREP3MSG, CBSGSPIREP4MSG))

    // Data ------------------------------------------------------------------------------

    DWORD           _dwReqNum;                  // Copy of _dwReqNum from request
    IN_ADDR         _ipaZ;                      // IP address of the client on the DMZ
    WORD            _ipportZ;                   // IP port of the client on the DMZ
    BYTE            _fNotFound;                 // TRUE if client not found (no auth-data enclosed)
};

// Used as a buffer size in places, so ensure it is large enough to hold whatever it may 
// receive.
C_ASSERT( CBSGSPIREPMSG >= CBSGSPIREP3MSG );

struct CSgMsgSetQValsReq : public CSgMsgHdr
{
    SGADDR          _sgaddr;                    // SGADDR of the client
    ULONGLONG       _qwUserId;                  // User id of the user
    DWORD           _dwContext;                 // Sender's context to be returned in reply

    // The rest of this entry contains a packed series of CQVal structures.
};

struct CSgMsgSetQValsRep : public CSgMsgHdr
{
    SGADDR          _sgaddr;                    // SGADDR of the client
    ULONGLONG       _qwUserId;                  // User id of the user
    DWORD           _dwContext;                 // Sender's context from corresponding request
    BYTE            _fNotFound;                 // TRUE if client not found
    BYTE            _fNoSuchUser;               // TRUE if SG doesn't know about qwUserId
};

struct CSgMsgKickReq : public CSgMsgHdr
{
    SGADDR          _sgaddr;                    // SGADDR of the client to kick
};

struct CSgMsgKickRep : public CSgMsgHdr
{
    SGADDR          _sgaddr;                    // SGADDR of the client that was kicked
    BYTE            _fNotFound;                 // TRUE if client not found
};

struct CSgMsgXbToXbForward : public CSgMsgHdr
{
    SGADDR          _sgaddr;                    // SGADDR of the target client

    // The rest of this entry contains the actual message being forwarded.
};

struct CSgMsgXbToXbForward2 : public CSgMsgHdr
{
    SGADDR          _sgaSender;              // SGADDR of the sender client
    SGADDR          _sgaTarget;              // SGADDR of the target client

    // The rest of this entry contains the actual message being forwarded.
};

// If _sgaddr._dwSpiSg and _sgaddr._qwXboxID are zero, then the whole SG is going offline
struct CSgMsgNotifyCliDelete : public CSgMsgHdr
{
    SGADDR          _sgaddr;                    // SGADDR of the client that is going offline
    DWORD           _dwTitleId;                 // The title the client was last in
};

struct CSgMsgNotifySpiUpdate : public CSgMsgHdr
{
    SGADDR          _sgaddr;                    // new SGADDR of the client
    DWORD           _dwSpiOld;                  // old spi of the client 
};

#define MAX_TITLE_DATA_BYTES        256

struct CSgMsgNotifyCliUpdate : public CSgMsgHdr
{
    SGADDR          _sgaddr;                    // SGADDR of the client that was updated
    ULONGLONG       _qwUserId;
    ULONGLONG       _qwXnkid;
    DWORD           _dwAuthFlags;
    DWORD           _dwState;
    DWORD           _dwTitleId;
    WORD            _cbTitleData;
    BYTE            _rgbTitleData[ MAX_TITLE_DATA_BYTES ];
};

struct CSgMsgNotifyCliTitleChange : public CSgMsgHdr
{
    SGADDR          _sgaddr;                    // SGADDR of the client that was updated
    DWORD           _dwOldTitleId;
    DWORD           _dwNewTitleId;
};

struct CSgMsgNotifyCliUserChange : public CSgMsgHdr
{
    #define SECMSG_CLIUSERCHANGE_TYPE_ADD   0x000000000 // Bit 0
    #define SECMSG_CLIUSERCHANGE_TYPE_DEL   0x000000001 // Bit 0

    SGADDR          _sgaddr;                    // SGADDR of the client that was updated
    ULONGLONG       _qwUserId[XONLINE_MAX_LOGON_USERS]; // Users updated on the client
    IN_ADDR         _ipaI;                      // IP address of the client on the Internet
    DWORD           _dwFlags;                   // Bit 0 -> 0 -> Add User(s)
                                                //       -> 1 -> Delete User(s)
};

// ====================================================================
// Xbox Diagonistics Server (XDS)
//

#define XBOX_SERIAL_NUMBER_LENGTH               12
#define IP_TIMESTAMP_SIG_SIZE                   20

//---------------------------------------------------------------------

// request types
typedef enum
{
    REFLECT_SAMEIPPORT = 0,
    REFLECT_DIFFERENTIP,
    REFLECT_SAMEIP_DIFFERENTPORT,
    REFLECT_ICMP,
    REFLECT_LOG
} XDS_REQUEST_TYPES;

//---------------------------------------------------------------------
//  Requests

//  UDP reflection request
struct XDS_REQUEST_HEADER
{
    WORD    _wProtocolVersion;
    WORD    _wRequestType;
};

//  UDP reflection request
struct XDS_REFLECTION_REQUEST : public XDS_REQUEST_HEADER
{
    WORD        _wReturnPacketSize;
    WORD        _wLengthOfReturnPayload;
    //BYTE        _abReturnPayload[_wLengthOfReturnPayload];
    //BYTE        _abZeroPadding[];
};

//  UDP ICMP request
struct XDS_ICMP_REQUEST : public XDS_REQUEST_HEADER
{
    BYTE        _abIPTimeStampSig[IP_TIMESTAMP_SIG_SIZE];
    ULONGLONG   _qwTimeStamp;
    //BYTE      _abZeroPadding[];
};

//  UDP Log request
struct XDS_LOG_REQUEST : public XDS_REQUEST_HEADER
{
    BYTE        _abIPTimeStampSig[IP_TIMESTAMP_SIG_SIZE];
    ULONGLONG   _qwTimeStamp;
    char        _acXboxSerialNumber[XBOX_SERIAL_NUMBER_LENGTH];
    BYTE        _abPPA1[XONLINE_PPA_HASH_SIZE];
    WORD        _cLogPayload;
    //BYTE        _abLogPayload[_cLogPayload];
    //BYTE        _abZeroPadding[];
};

//---------------------------------------------------------------------
//  Replies

//  UDP reflection reply
struct XDS_REFLECTION_REPLY
{
    BYTE        _abIPTimeStampSig[IP_TIMESTAMP_SIG_SIZE];
    ULONGLONG   _qwTimeStamp;
    DWORD       _dwClientSourceIP;
    WORD        _wClientSourcePort;
    WORD        _cReturnPayload;
    //BYTE        _abReturnPayload[_cReturnPayload];
    //BYTE        _abZeroPadding[];
};

//  UDP Log Reply
struct XDS_LOG_REPLY
{
    ULONGLONG   _qwTimeStamp;
};

#include <poppack.h>

#endif // __cplusplus

//@@END_MSINTERNAL

#ifdef __cplusplus
}
#endif

#endif

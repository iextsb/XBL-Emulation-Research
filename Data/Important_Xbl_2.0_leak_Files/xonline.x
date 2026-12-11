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
//@@BEGIN_CLIENTONLY
//@@END_MSINTERNAL

//
// XOnline Startup & Cleanup
//

typedef struct _XONLINE_STARTUP_PARAMS {

    DWORD           dwMaxPrivatePool;

} XONLINE_STARTUP_PARAMS, *PXONLINE_STARTUP_PARAMS;

XBOXAPI
HRESULT
WINAPI
XOnlineStartup(
    IN const XONLINE_STARTUP_PARAMS*  pxosp
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCleanup();

//@@BEGIN_MSINTERNAL
//@@END_CLIENTONLY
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
//@@BEGIN_CLIENTONLY
//@@END_MSINTERNAL

//
// XOnline Task Pump
//

DECLARE_HANDLE(XONLINETASK_HANDLE);
typedef XONLINETASK_HANDLE* PXONLINETASK_HANDLE;

//@@BEGIN_MSINTERNAL
// Define the global state values
//@@END_MSINTERNAL
#define XONLINETASK_S_RUNNING                   (S_OK)
#define XONLINETASK_S_SUCCESS                   _HRESULT_TYPEDEF_(0x001500F0L)
#define XONLINETASK_S_RESULTS_AVAIL             _HRESULT_TYPEDEF_(0x001500F1L)
#define XONLINETASK_S_RUNNING_IDLE              _HRESULT_TYPEDEF_(0x001500F2L)


XBOXAPI
HRESULT
WINAPI
XOnlineTaskContinue(
    IN XONLINETASK_HANDLE hTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTaskClose(
    IN XONLINETASK_HANDLE hTask
    );

//@@BEGIN_MSINTERNAL
//@@END_CLIENTONLY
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
//@@BEGIN_CLIENTONLY
//@@END_MSINTERNAL

#pragma pack(push, 4)

#define XONLINE_USER_RESERVED_SIZE              72
#define XONLINE_MAX_STORED_ONLINE_USERS         16

//@@BEGIN_MSINTERNAL
//
// Used in dwUserOptions in XONLINE_USER
//
//@@END_MSINTERNAL

#define XONLINE_USER_OPTION_REQUIRE_PASSCODE    0x00000001
#define XONLINE_USER_OPTION_CAME_FROM_MU        0x80000000
#define XONLINE_USER_OPTION_MU_PORT_MASK        0x60000000
#define XONLINE_USER_OPTION_MU_PORT_SHIFT               29
#define XONLINE_USER_OPTION_MU_SLOT_MASK        0x10000000
#define XONLINE_USER_OPTION_MU_SLOT_SHIFT               28

typedef struct _XONLINE_USER {
    XUID xuid;
    CHAR szGamertag[XONLINE_GAMERTAG_SIZE];
    DWORD dwUserOptions;
    BYTE passcode[XONLINE_PASSCODE_LENGTH];
    BYTE reserved[XONLINE_USER_RESERVED_SIZE];
    HRESULT hr;
} XONLINE_USER, *PXONLINE_USER;

typedef struct _XONLINE_SERVICE_INFO{
    DWORD          dwServiceID;
    IN_ADDR        serviceIP;
    WORD           wServicePort;
    WORD           wReserved;
} XONLINE_SERVICE_INFO, *PXONLINE_SERVICE_INFO;

#pragma pack(pop)


XBOXAPI
HRESULT
WINAPI
XOnlineGetUsers(
    OUT PXONLINE_USER pUsers,
    OUT DWORD *pdwUsers
    );

XBOXAPI
HRESULT
WINAPI
XOnlineLogon(
    IN const XONLINE_USER *pUsers,
    IN const DWORD *pdwServiceIDs,
    IN DWORD dwServices,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE pHandle
    );

XBOXAPI
HRESULT
WINAPI
XOnlineLogonTaskGetResults(
    IN XONLINETASK_HANDLE hLogonTask
    );


XBOXAPI
HRESULT
WINAPI
XOnlineChangeLogonUsers(
    IN const XONLINE_USER *pUsers,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE pHandle
    );

XBOXAPI
HRESULT
WINAPI
XOnlineChangeLogonUsersTaskGetResults(
    IN XONLINETASK_HANDLE hLogonTask,
    OUT HRESULT *phr
    );

XBOXAPI
PXONLINE_USER
WINAPI
XOnlineGetLogonUsers();

XBOXAPI
XONLINE_NAT_TYPE
WINAPI
XOnlineGetNatType();

XBOXAPI
HRESULT
WINAPI
XOnlineGetServiceInfo(
    IN DWORD dwServiceID,
    OUT PXONLINE_SERVICE_INFO pServiceInfo
    );

XBOXAPI
HRESULT
WINAPI
XOnlineSilentLogon(
    IN const DWORD *pdwServiceIDs,
    IN DWORD dwServices,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE pHandle
    );

//
// Preserving state across reboots
//

// This should be same as XONLINE_MAX_NUMBER_SERVICE
#define XONLINE_MAX_LOGON_STATE_SERVICES    16
#define XONLINE_LOGON_STATE_SIZE    (XONLINE_MAX_LOGON_USERS * sizeof(XONLINE_USER) + XONLINE_MAX_LOGON_STATE_SERVICES * sizeof(DWORD))

#define XONLINE_LOGON_STATE_TYPE 0x4C
#define XONLINE_LOGON_STATE_VERSION 1

typedef struct _XONLINE_LOGON_STATE {
    BYTE bType;
    BYTE bVersion;
    WORD cbSize;
    BYTE Data[XONLINE_LOGON_STATE_SIZE];
} XONLINE_LOGON_STATE, *PXONLINE_LOGON_STATE;

//
// Launch data passed to Downloader.XBE
//

#define LAUNCH_DATA_DOWNLOADER_ID  'dl01'

typedef struct _LD_DOWNLOADER {
    DWORD dwID;
    DWORD dwBitFilter;
    BYTE  bPremiumLogonPort;
    BYTE  Reserved1[3];
    DWORD Reserved2;
    XONLINE_LOGON_STATE LogonState;
    BYTE  UserDefined[MAX_LAUNCH_DATA_SIZE - (20 + XONLINE_LOGON_STATE_SIZE)];
} LD_DOWNLOADER, *PLD_DOWNLOADER;


XBOXAPI
HRESULT
WINAPI
XOnlineSaveLogonState(
    OUT PXONLINE_LOGON_STATE pLogonState
    );

XBOXAPI
HRESULT
WINAPI
XOnlineRetrieveLogonState(
    IN const XONLINE_LOGON_STATE *pLogonState,
    OUT PXONLINE_USER pUsers,
    OUT DWORD *pdwServiceIDs,
    IN OUT DWORD *pdwServices
    );

//@@BEGIN_MSINTERNAL

//----------------------------------------------------------------------------
//
// Postal code lookup
//
//----------------------------------------------------------------------------

#pragma pack(push, 1)

typedef struct {
    LPWSTR  wszPostalCode;
    LPWSTR  wszProvince;
    LPWSTR  wszCity;
    LPWSTR  wszStreet;
} XONLINE_POSTAL_LOOKUP_RESULT;

typedef XONLINE_POSTAL_LOOKUP_RESULT *PXONLINE_POSTAL_LOOKUP_RESULT;

#pragma pack(pop)

//
// Postal Code lookup methods for the Dash
//
XBOXAPI
HRESULT
WINAPI
_XOnlinePostalCodeLookup(
    IN BYTE bCountryCode,
    IN LPCWSTR wszPostalCode,
    IN DWORD dwMaxResults,
    IN HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlinePostalCodeLookupGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT DWORD *pdwResults,
    OUT PXONLINE_POSTAL_LOOKUP_RESULT *ppResults
    );

//
// Storage service
//

typedef struct _XONLINE_REMOTE_FILE_REFERENCE
{
    BYTE abReserved[72];

} XONLINE_REMOTE_FILE_REFERENCE;

//@@END_MSINTERNAL

//
// XOnline Title Update (Security updates)
//

XBOXAPI
HRESULT
WINAPI
XOnlineTitleUpdate(
    IN DWORD dwContext
    );

//
// Signature Service APIs
//

typedef struct
{
    DWORD   cbDigest;
    PBYTE   pbDigest;
    DWORD   cbOnlineSignature;
    PBYTE   pbOnlineSignature;

} XONLINE_SIGNATURE_TO_VERIFY;

typedef XONLINE_SIGNATURE_TO_VERIFY *PXONLINE_SIGNATURE_TO_VERIFY;

XBOXAPI
HRESULT
WINAPI
XOnlineSignatureVerify(
    IN const XONLINE_SIGNATURE_TO_VERIFY *rgSignaturesToVerify,
    IN DWORD dwSignaturesToVerify,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineSignatureVerifyGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT HRESULT **prgHresults,
    OUT DWORD *pdwHresults
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStorageUpload(
    IN HANDLE hServerFileReference,
    IN LPCSTR szDirectory,
    IN DWORD dwUploadFlags,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

typedef enum
{
    XONLINESTORAGE_FACILITY_INVALID = 0,
    XONLINESTORAGE_FACILITY_STATS,
    XONLINESTORAGE_FACILITY_MESSAGING,
    XONLINESTORAGE_FACILITY_TEAMS,
    XONLINESTORAGE_FACILITY_PER_TITLE,
    XONLINESTORAGE_FACILITY_PER_USER_TITLE,
    XONLINESTORAGE_FACILITY_MAX

} XONLINESTORAGE_FACILITY;

#define XONLINESTORAGE_MAX_PATH                 256

XBOXAPI
HRESULT
WINAPI
XOnlineStorageCreateServerPath(
    IN DWORD dwFacility,
    IN ULONGLONG qwUserID,
    IN ULONGLONG qwTeamID,
    IN LPCWSTR wszStorageFileName,
    OUT LPWSTR wszStorageServerPath,
    IN OUT DWORD *pcchStorageServerPath
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStorageUploadByServerPath(
    IN DWORD dwFacility,
    IN DWORD dwUserIndex,
    IN LPCWSTR wszStorageFileName,
    IN FILETIME ftServerExpirationDate,
    IN LPCSTR szDirectory,
    IN DWORD dwUploadFlags,
    IN HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStorageDownload(
    IN DWORD dwFacility,
    IN DWORD dwUserIndex,
    IN LPCWSTR wszStoragePath,
    IN LPCSTR szInstallDirectory,
    IN DWORD dwDownloadFlags,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStorageUploadFromMemory(
    IN DWORD dwFacility,
    IN DWORD dwUserIndex,
    IN LPCWSTR wszStorageFileName,
    IN FILETIME ftServerExpirationDate,
    IN PBYTE pbDataToUpload,
    IN DWORD cbDataToUpload,
    IN DWORD dwUploadFlags,
    IN HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStorageDownloadToMemory(
    IN DWORD dwFacility,
    IN DWORD dwUserIndex,
    IN LPCWSTR wszStoragePath,
    IN PBYTE pbReceiveBuffer,
    IN DWORD cbReceiveBuffer,
    IN DWORD dwDownloadFlags,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStorageDownloadToMemoryGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT OPTIONAL PBYTE *ppbReceivedData,
    OUT OPTIONAL DWORD *pcbReceivedData,
    OUT OPTIONAL DWORD *pcbDataTotal,
    OUT OPTIONAL ULONGLONG *pqwOwnerPuid,
    OUT OPTIONAL FILETIME *pftCreationDate
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStorageDeleteFile(
    IN DWORD dwFacility,
    IN DWORD dwUserIndex,
    IN LPCWSTR wszStorageFileName,
    IN HANDLE hWorkEvent,
    OUT XONLINETASK_HANDLE *phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStorageEnumerate(
    IN DWORD dwFacility,
    IN DWORD dwUserIndex,
    IN LPCWSTR wszStorageEnumerationPath,
    IN DWORD dwStartingIndex,
    IN DWORD cMaxResultsToReturn,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

typedef enum
{
    XONLINESTORAGE_CONTENT_TYPE_PACKAGE = 0,
    XONLINESTORAGE_CONTENT_TYPE_BLOB = 1,

} XONLINESTORAGE_CONTENT_TYPE;

#pragma pack(push, 1)

typedef struct
{
    DWORD dwTitleID;
    DWORD dwTitleVersion;
    ULONGLONG qwOwnerPUID;
    BYTE bCountryID;
    ULONGLONG qwReserved;
    DWORD dwContentType;
    DWORD dwStorageSize;
    DWORD dwInstalledSize;
    FILETIME ftCreated;
    FILETIME ftLastModified;
    WORD wAttributesSize;
    WORD cchPathName;
    LPCWSTR wszPathName;
    PBYTE pbAttributes;

} XONLINESTORAGE_FILE_INFO, *PXONLINESTORAGE_FILE_INFO;

#pragma pack(pop)

XBOXAPI
HRESULT
WINAPI
XOnlineStorageEnumerateGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT DWORD *pdwTotalResults,
    OUT DWORD *pdwResultsReturned,
    OUT PXONLINESTORAGE_FILE_INFO **prgpStorageFileInfo
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStorageGetProgress(
    IN XONLINETASK_HANDLE hTask,
    OUT OPTIONAL DWORD *pdwPercentDone,
    OUT OPTIONAL ULONGLONG *pqwNumerator,
    OUT OPTIONAL ULONGLONG *pqwDenominator
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStorageGetInstallLocation(
    IN DWORD dwFacility,
    IN LPCWSTR wszStoragePath,
    OUT LPSTR szLocation,
    IN OUT DWORD *pdwLocationSize
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStorageSetFamilyTitleID(
    IN DWORD dwTitleID
    );

//@@BEGIN_MSINTERNAL
// Note: make sure the LD_UPDATE struct is in-sync with LD_FROM_UPDATE struct in xbox.x!
//@@END_MSINTERNAL

typedef struct
{
    DWORD   dwContext;
    DWORD   dwReserved[6];
    BYTE    Data[MAX_LAUNCH_DATA_SIZE - 28];

} LD_UPDATE, *PLD_UPDATE;

XBOXAPI
HRESULT
WINAPI
XOnlineTitleUpdateEx(
    IN const LD_UPDATE *pldUpdate
    );

//
// XOnline Offerings
//

#define XO_CURRENCY_EUR     1
#define XO_CURRENCY_GBP     2
#define XO_CURRENCY_JPY     4
#define XO_CURRENCY_KRW     8

//@@BEGIN_MSINTERNAL
//
//  Enumeration of tax types
//
//@@END_MSINTERNAL

typedef enum {
    NO_TAX = 0,
    DEFAULT,
    GST,
    VAT,
    TAX_NOT_APPLICABLE
} XONLINE_TAX_TYPE;


//@@BEGIN_MSINTERNAL
//
//  Structure that represents a price.
//
//@@END_MSINTERNAL

typedef struct _XONLINE_PRICE{
    DWORD               dwWholePart;
    DWORD               dwFractionalPart;
    WCHAR               rgwchISOCurrencyCode[3];
    BOOL                fOfferingIsFree;
    XONLINE_TAX_TYPE    Tax;
    BYTE                bCurrencyFormat;
} XONLINE_PRICE, *PXONLINE_PRICE;


//@@BEGIN_MSINTERNAL
//
//  Enumeration of offer frequencies
//
//@@END_MSINTERNAL

typedef enum {
    ONE_TIME_CHARGE = 0,
    MONTHLY,
    QUARTERLY,
    BIANNUALLY,
    ANNUALLY
} XONLINE_OFFERING_FREQUENCY;

//@@BEGIN_MSINTERNAL
//
//  Structure that incorporates the results of a Details call (information about an offering)
//
//@@END_MSINTERNAL

typedef struct _XONLINEOFFERING_DETAILS{
    PBYTE                       pbDetailsBuffer;            // Pointer to buffer of details blob
    DWORD                       dwDetailsBuffer;            // Length of details blob
    DWORD                       dwInstances;                // Count of currently-owned instances
    XONLINE_PRICE               Price;                      // price strcture
    DWORD                       dwFreeMonthsBeforeCharge;   // free months before charge begins
    DWORD                       dwDuration;                 // duration of the recurring charge (months)
    XONLINE_OFFERING_FREQUENCY  Frequency;                  // how often charges are made
} XONLINEOFFERING_DETAILS, *PXONLINEOFFERING_DETAILS;


XBOXAPI
HRESULT
WINAPI
XOnlineOfferingPurchase(
    IN DWORD dwUserIndex,
    IN XOFFERING_ID OfferingId,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineOfferingCancel(
    IN DWORD dwUserIndex,
    IN XOFFERING_ID OfferingId,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineOfferingDetails(
    IN DWORD dwUserIndex,
    IN XOFFERING_ID OfferingId,
    IN DWORD dwLanguage,
    IN DWORD dwDescriptionIndex,
    OUT OPTIONAL PBYTE pbBuffer,
    IN DWORD dwBufferSize,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineOfferingDetailsGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINEOFFERING_DETAILS pDetails
    );

XBOXAPI
DWORD
WINAPI
XOnlineOfferingDetailsMaxSize(
    IN DWORD dwTitleSpecificDataMaxSize
    );

XBOXAPI
HRESULT
WINAPI
XOnlineOfferingPriceFormat(
    IN OUT XONLINE_PRICE *pPrice,
    IN OUT LPWSTR lpFormattedPrice,
    IN OUT DWORD *pdwLength,
    IN DWORD dwExtendedCharsFilter
    );


//@@BEGIN_MSINTERNAL
// (..for now, as we only expect this to be used via XOnlineContentVerify)
//

// user flags
#define XONLINE_LOGON_CONTROLLER1    0x0001   // logged-in user at controller 1
#define XONLINE_LOGON_CONTROLLER2    0x0002   // logged-in user at controller 2
#define XONLINE_LOGON_CONTROLLER3    0x0004   // logged-in user at controller 3
#define XONLINE_LOGON_CONTROLLER4    0x0008   // logged-in user at controller 4
#define XONLINE_LOGON_MACHINE        0x0010   // machine account
#define XONLINE_LOGON_ALL            0xffff   // machine and all logged-in users


//
// XOnline Content Delivery
//

XBOXAPI
HRESULT
WINAPI
XOnlineContentInstallFromDVD(
    IN LPCSTR lpResourcePath,
    IN DWORD dwTitleId,
    IN XOFFERING_ID OfferingId,
    IN DWORD dwBitFlags,
    IN const BYTE *pbSymmetricKey,
    IN DWORD dwSymmetricKeySize,
    IN const BYTE *pbPublicKey,
    IN DWORD dwPublicKeySize,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

//
// Autoupdate
//

typedef struct _LAUNCH_UPDATE_INFO
{
    DWORD dwReason;
    DWORD dwContext;
    DWORD dwParameter1;
    DWORD dwParameter2;
    DWORD dwTitleId;
    DWORD dwUpdateFlags;
    DWORD dwBaseVersion;
    BYTE  Data[MAX_LAUNCH_DATA_SIZE - 28];
} LAUNCH_UPDATE_INFO, *PLAUNCH_UPDATE_INFO;

#define IS_NEW_DASH_FEATURE(dwReason) (((dwReason) & 0x80000000)?TRUE:FALSE)

XBOXAPI
HRESULT
WINAPI
XOnlineDashUpdate(
    IN const LAUNCH_DATA *pld
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTitleUpdateInternal(
    IN DWORD dwTitleId,
    IN DWORD dwTitleOldVersion,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTitleUpdateFromDVDInternal(
    IN LPCSTR lpUpdatePath,
    IN DWORD dwTitleId,
    IN DWORD dwTitleOldVersion,
    IN const BYTE *pbSymmetricKey,
    IN DWORD dwSymmetricKeySize,
    IN const BYTE *pbPublicKey,
    IN DWORD dwPublicKeySize,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTitleUpdateGetProgress(
    IN XONLINETASK_HANDLE hTask,
    OUT OPTIONAL DWORD *pdwPercentDone,
    OUT OPTIONAL ULONGLONG *pqwNumerator,
    OUT OPTIONAL ULONGLONG *pqwDenominator
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTitleUpdateGetSize(
    IN XONLINETASK_HANDLE hTask,
    OUT DWORD *pdwTotalInstalledSizeInBlocks,
    OUT DWORD *pdwAdditionalBlocksRequired
    );

XBOXAPI
DWORD
WINAPI
XoUpdateLaunchNewImageInternal(
    IN LPCSTR lpTitlePath,
    IN PLAUNCH_DATA pLaunchData,
    IN DWORD dwFlags,
    IN DWORD dwIntendedLaunchInfoType
    );

//@@END_MSINTERNAL

//@@BEGIN_MSINTERNAL
//@@END_CLIENTONLY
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
//@@BEGIN_CLIENTONLY
//@@END_MSINTERNAL


XBOXAPI
HRESULT
WINAPI
XOnlineOfferingIsNewContentAvailable(
    IN DWORD dwBitFilter,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


//@@BEGIN_MSINTERNAL
//
// Function to kick off an offering enumeration request for the current title.
//
// The caller must pass in a pEnumParams data structure to specify the enumeration
// parameters:
//   dwOfferingType - The type of offerings the caller is interested in.
//   dwBitFilter - Return offerings that have one or more of the specified bits set
//   dwMaxResults - Hints the number of results the caller wishes the server to
//          return in each batch. Setting this to zero indicates that the server
//          should try to pack as many results into the supplied client buffer.
//          If the client buffer is not large enough to hold the specified number
//          of records, the server may return less records than specified. Use
//          the XOnlineOfferingMaxSize API to calculate the max buffer size required
//          to hold the desired number of results.
//   ftActiveAfter - Return offerings activated on or after this date
//          (required for online)
//
// This API requires a work buffer that can either be supplied by the caller, or
// can be allocated as part of the task context (if NULL). cbBuffer specifies the
// size of the buffer either case. It is the caller's responsibility to ensure that
// the buffer size is large enough to hold at least one offering record.
//
// if XOnlineTaskContinue returns XONLINETASK_S_SUCCESS, then the enumeration has
// completed successfully. The caller should call XOnlineOfferingEnumerateGetResults
// the get the final list of enumeration records. On the other hand, if this function
// returns XONLINETASK_S_RESULTS_AVAIL, this means that a batch of enumeration records
// are available, and that there are more results after these. The caller should also
// call XOnlineOfferingEnumerateGetResults to get the current batch of results, and
// then continue to call XOnlineTaskContinue to get the next batch of results.
//
//@@END_MSINTERNAL

XBOXAPI
HRESULT
WINAPI
XOnlineOfferingEnumerate(
    IN DWORD dwUserIndex,
    IN const XONLINEOFFERING_ENUM_PARAMS *pEnumParams,
    OUT OPTIONAL PBYTE pbBuffer,
    IN DWORD dwBufferSize,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

//@@BEGIN_MSINTERNAL
//
// Function to retrieve the results of an offering enumeration.
//
// Note: Callers will NOT have to free prgpOfferingInfo when they are done,
// but they must call XOnlineTaskClose(hTask) AFTER they are done with
// prgpOfferingInfo.
//
// prgpOfferingInfo returns a pointer to a vector of pointers to
// XONLINEOFFERING_INFO structures (vs. pointer to an array of pointers to
// structs). i.e. ((*prgpOfferingInfo)[i])->wszName is the name of the ith
// returned record.
//
// *pfMoreResults will indicate if there are more results available for this
// search criteria.
//
//@@END_MSINTERNAL

XBOXAPI
HRESULT
WINAPI
XOnlineOfferingEnumerateGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINEOFFERING_INFO **prgpOfferingInfo,
    OUT DWORD *pdwReturnedResults,
    OUT BOOL *pfMoreResults
    );

//@@BEGIN_MSINTERNAL
//
// Utility function to determine the absolute upper bound memory
// requirements for receiving a specified number of offering entries.
//
// The max size is calculated based on pEnumParams->Device and
// pEnumDevice->dwMaxResults. cbTitleSpecificDataMaxSize is an
// optional parameter that allows the title to override the max size
// for the rgbTitleSpecificData blob (to conserve memory). If this
// value is zero, then the hard limit for the blob size will be used
// in the calculations (which results in a bigger memory requirement).
//
//@@END_MSINTERNAL

XBOXAPI
DWORD
WINAPI
XOnlineOfferingEnumerateMaxSize(
    IN const XONLINEOFFERING_ENUM_PARAMS *pEnumParams,
    IN OPTIONAL DWORD dwTitleSpecificDataMaxSize
    );

//@@BEGIN_MSINTERNAL
//
// Function to kick off downloading and installing a
// content package as specified by the ID.
//
//@@END_MSINTERNAL

XBOXAPI
HRESULT
WINAPI
XOnlineContentInstall(
    IN XOFFERING_ID OfferingId,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

//@@BEGIN_MSINTERNAL
//
// Function to get the progress of an active content installation
//
//@@END_MSINTERNAL

XBOXAPI
HRESULT
WINAPI
XOnlineContentInstallGetProgress(
    IN XONLINETASK_HANDLE hTask,
    OUT OPTIONAL DWORD *pdwPercentDone,
    OUT OPTIONAL ULONGLONG *pqwNumerator,
    OUT OPTIONAL ULONGLONG *pqwDenominator
    );

XBOXAPI
HRESULT
WINAPI
XOnlineContentInstallGetSize(
    IN XONLINETASK_HANDLE hTask,
    OUT DWORD *pdwTotalInstalledSizeInBlocks,
    OUT DWORD *pdwAdditionalBlocksRequired
    );

XBOXAPI
HRESULT
WINAPI
XOnlineContentSetSecurityKey(
    IN const BYTE *pbSecretKey
    );


//@@BEGIN_MSINTERNAL
//@@END_CLIENTONLY
//@@END_MSINTERNAL

//
// Messaging
//

#define XONLINE_MAX_NUM_MESSAGES        125
#define XONLINE_MAX_MESSAGE_RECIPIENTS  100
#define XONLINE_MAX_MESSAGE_DETAILS     4096

//@@BEGIN_MSINTERNAL
//@@BEGIN_CLIENTONLY
//@@END_MSINTERNAL
DECLARE_HANDLE(XONLINE_MSG_HANDLE);
typedef XONLINE_MSG_HANDLE* PXONLINE_MSG_HANDLE;
//@@BEGIN_MSINTERNAL
//@@END_CLIENTONLY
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

//@@BEGIN_CLIENTONLY
//@@END_MSINTERNAL

#pragma pack(push, 8)
typedef struct _XONLINE_MSG_SUMMARY
{
    XUID                xuidSender;                          // User ID of sender
    BYTE                bMsgType;                            // Type of the message
    ULONGLONG           qwMessageContext;                    // Message specific context value
    FILETIME            ftSentTime;                          // Time at which message was sent, in Coordinated Universal Time (UTC) format
    DWORD               dwMessageID;                         // ID of message
    DWORD               dwMessageFlags;                      // Flags describing message
    DWORD               dwSenderTitleID;                     // ID of title in which message was sent
    WORD                wExpireMinutes;                      // An offset in minutes from the sent time
    WORD                cbDetails;                           // Size of details blob, excluding downloadable content
    char                szSenderName[XONLINE_GAMERTAG_SIZE - 1]; // Gamer tag of sender
} XONLINE_MSG_SUMMARY, *PXONLINE_MSG_SUMMARY;
#pragma pack(pop)

#pragma pack(push, 8)
typedef struct _XONLINE_MSG_SUMMARY_2
{
    XUID                xuidSender;                          // User ID of sender
    BYTE                bMsgType;                            // Type of the message
    ULONGLONG           qwMessageContext;                    // Message specific context value
    FILETIME            ftSentTime;                          // Time at which message was sent, in Coordinated Universal Time (UTC) format
    DWORD               dwMessageID;                         // ID of message
    DWORD               dwMessageFlags;                      // Flags describing message
    DWORD               dwSenderTitleID;                     // ID of title in which message was sent
    WORD                wExpireMinutes;                      // An offset in minutes from the sent time
    WORD                cbDetails;                           // Size of details blob, excluding downloadable content
    CHAR                szSenderName[XONLINE_GAMERTAG_SIZE - 1]; // Gamer tag of sender
    WCHAR               szSubject[XONLINE_MAX_SUBJECT_SIZE]; // Subject line
} XONLINE_MSG_SUMMARY_2, *PXONLINE_MSG_SUMMARY_2;
#pragma pack(pop)

typedef struct _XONLINE_MSG_SEND_RESULT
{
    XUID        xuidRecipient;  // User ID of recipient
    HRESULT     hr;             // Result code of send to recipient
    DWORD       dwMessageID;    // Message ID of send to recipient, if successful
} XONLINE_MSG_SEND_RESULT, *PXONLINE_MSG_SEND_RESULT;


XBOXAPI
HRESULT
WINAPI
XOnlineMessageEnumerate(
    IN DWORD dwUserIndex,
    OUT XONLINE_MSG_SUMMARY *pMsgSummaries,
    OUT DWORD *pdwNumMsgSummaries
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageSummary(
    IN DWORD dwUserIndex,
    IN DWORD dwMessageID,
    OUT XONLINE_MSG_SUMMARY *pMsgSummary
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageDetails(
    IN DWORD dwUserIndex,
    IN DWORD dwMessageID,
    IN DWORD dwMessageFlagsToSet,
    IN DWORD dwMessageFlagsToClear,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageDetailsGetResultsSummary(
    IN XONLINETASK_HANDLE hTask,
    OUT OPTIONAL XONLINE_MSG_SUMMARY *pMsgSummary,
    OUT OPTIONAL DWORD *pdwNumProperties,
    OUT OPTIONAL ULONGLONG *pqwAttachmentsSize
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageDetailsGetResultsProperty(
    IN XONLINETASK_HANDLE hTask,
    IN WORD wPropTag,
    IN DWORD dwPropValueBufferSize,
    IN OUT OPTIONAL PVOID pPropValue,
    OUT OPTIONAL DWORD *pdwPropValueSize,
    OUT OPTIONAL DWORD *pdwAttachmentFlags
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageDownloadAttachmentToMemory(
    IN XONLINETASK_HANDLE hDetailsTask,
    IN WORD wPropTag,
    IN OUT PBYTE pbBuffer,
    IN DWORD dwBufferSize,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phDownloadTask
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageDownloadAttachmentToMemoryGetResults(
    IN XONLINETASK_HANDLE hDownloadTask,
    OUT OPTIONAL PBYTE *ppbReceivedData,
    OUT OPTIONAL DWORD *pdwReceivedDataSize,
    OUT OPTIONAL DWORD *pdwTotalDataSize
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageDownloadAttachmentToDirectory(
    IN XONLINETASK_HANDLE hDetailsTask,
    IN WORD wPropTag,
    IN LPCSTR lpLocalPath,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phDownloadTask
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageDownloadAttachmentGetProgress(
    IN XONLINETASK_HANDLE hDownloadTask,
    OUT OPTIONAL DWORD *pdwPercentDone,
    OUT OPTIONAL ULONGLONG *pqwNumerator,
    OUT OPTIONAL ULONGLONG *pqwDenominator
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageSetFlags(
    IN DWORD dwUserIndex,
    IN DWORD dwMessageID,
    IN DWORD dwMessageFlagsToSet,
    IN DWORD dwMessageFlagsToClear,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageDelete(
    IN DWORD dwUserIndex,
    IN DWORD dwMessageID,
    IN BOOL fBlockSender
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageCreate(
    IN BYTE bMsgType,
    IN WORD wNumProperties,
    IN WORD wExpectedValuesSize,
    IN ULONGLONG qwMessageContext,
    IN DWORD dwMessageFlags,
    IN WORD wExpireMinutes,
    OUT XONLINE_MSG_HANDLE *phMsg
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageDestroy(
    IN XONLINE_MSG_HANDLE hMsg
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageSetProperty(
    IN XONLINE_MSG_HANDLE hMsg,
    IN WORD wPropTag,
    IN DWORD dwPropValueSize,
    IN const VOID *pPropValue,
    IN DWORD dwAttachmentFlags
    );

//@@BEGIN_MSINTERNAL

XBOXAPI
HRESULT
WINAPI
_XOnlineMessageGetProperty(
    IN XONLINE_MSG_HANDLE hMsg,
    IN WORD wPropTag,
    IN DWORD dwPropValueBufferSize,
    IN OUT OPTIONAL PVOID pPropValue,
    OUT OPTIONAL DWORD *pdwPropValueSize,
    OUT OPTIONAL DWORD *pdwAttachmentFlags
    );

//@@END_MSINTERNAL

XBOXAPI
HRESULT
WINAPI
XOnlineMessageSend(
    IN DWORD dwUserIndexSender,
    IN XONLINE_MSG_HANDLE hMsg,
    IN DWORD dwRecipientCount,
    IN const XUID *pxuidRecipients,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageSendGetProgress(
    IN XONLINETASK_HANDLE hTask,
    OUT OPTIONAL DWORD *pdwPercentDone,
    OUT OPTIONAL ULONGLONG *pqwNumerator,
    OUT OPTIONAL ULONGLONG *pqwDenominator
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageSendGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT XONLINE_MSG_SEND_RESULT *pMsgSendResults
    );


XBOXAPI
HRESULT
WINAPI
XOnlineMessageRevoke(
    IN DWORD dwUserIndex,
    IN DWORD dwNumMsgSendResults,
    IN const XONLINE_MSG_SEND_RESULT *pMsgSendResults,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
BOOL
WINAPI
XOnlineMessageSetSummaryRefresh(
    IN BOOL fEnable
    );

XBOXAPI
HRESULT
WINAPI
XOnlineMessageEnableReceivingFamilyTitleIDs(
    IN DWORD dwNumTitleIDs,
    IN const DWORD *pdwTitleIDs
    );

XBOXAPI
HRESULT
WINAPI
XOnlineMessageSetSendingFamilyTitleID(
    IN DWORD dwTitleID
    );

//@@BEGIN_MSINTERNAL
//@@END_CLIENTONLY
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

//@@BEGIN_CLIENTONLY
//@@END_MSINTERNAL
#pragma pack(push, 1)

//@@BEGIN_MSINTERNAL
// This is identical to XMATCH_SEARCHRESULT, but the name of the first member is
// changed to hide it from clients.
//@@END_MSINTERNAL
typedef struct _XONLINE_MATCH_SEARCHRESULT
{
    DWORD     dwReserved;
    XNKID     SessionID;
    XNADDR    HostAddress;
    XNKEY     KeyExchangeKey;
    DWORD     dwPublicOpen;
    DWORD     dwPrivateOpen;
    DWORD     dwPublicFilled;
    DWORD     dwPrivateFilled;
    DWORD     dwNumAttributes;
} XONLINE_MATCH_SEARCHRESULT, *PXONLINE_MATCH_SEARCHRESULT;

#pragma pack(pop)

XBOXAPI
HRESULT
WINAPI
XOnlineMatchSessionCreate(
    IN DWORD dwPublicFilled,
    IN DWORD dwPublicOpen,
    IN DWORD dwPrivateFilled,
    IN DWORD dwPrivateOpen,
    IN DWORD dwNumAttributes,
    IN OUT PXONLINE_ATTRIBUTE pAttributes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineMatchSessionUpdate(
    IN XNKID SessionID,
    IN DWORD dwPublicFilled,
    IN DWORD dwPublicOpen,
    IN DWORD dwPrivateFilled,
    IN DWORD dwPrivateOpen,
    IN DWORD dwNumAttributes,
    IN OUT PXONLINE_ATTRIBUTE pAttributes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineMatchSessionGetInfo(
    IN XONLINETASK_HANDLE hTask,
    OUT XNKID *pSessionID,
    OUT XNKEY *pKeyExchangeKey
    );

XBOXAPI
HRESULT
WINAPI
XOnlineMatchSessionDelete(
    IN XNKID SessionID,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineMatchSessionFindFromID(
    IN XNKID SessionID,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineMatchSearch(
    IN DWORD dwProcedureIndex,
    IN DWORD dwNumResults,
    IN DWORD dwNumAttributes,
    IN const XONLINE_ATTRIBUTE *pAttributes,
    IN DWORD dwResultsLen,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineMatchSearchGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINE_MATCH_SEARCHRESULT **prgpSearchResults,
    OUT DWORD *pdwReturnedResults
    );

XBOXAPI
HRESULT
WINAPI
XOnlineMatchSearchParse(
    IN const XONLINE_MATCH_SEARCHRESULT *pSearchResult,
    IN DWORD dwNumSessionAttributes,
    IN const XONLINE_ATTRIBUTE_SPEC *pSessionAttributeSpec,
    OUT PVOID pQuerySession
    );

XBOXAPI
DWORD
WINAPI
XOnlineMatchSearchResultsLen(
    IN DWORD dwNumResults,
    IN DWORD dwNumSessionAttributes,
    IN const XONLINE_ATTRIBUTE_SPEC *pSessionAttributeSpec
    );


//
// Title Name
//

#define MAX_TITLENAME_LEN 40
#define MAX_TITLENAME_SIZE (MAX_TITLENAME_LEN * sizeof(WCHAR))

//@@BEGIN_MSINTERNAL

HRESULT
WINAPI
XOnlineTitleNameStartup(
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

HRESULT
WINAPI
XOnlineTitleNameLookup(
    IN DWORD dwTitleId,
    IN DWORD dwLanguage,
    IN DWORD dwMaxTitleNameChars,
    OUT LPWSTR lpTitleName
    );

HRESULT
WINAPI
XOnlineTitleNameSetName(
    IN DWORD dwTitleId,
    IN DWORD dwLanguage,
    IN LPCWSTR lpTitleName
    );

HRESULT
WINAPI
XOnlineTitleNameReset(
    );

//@@END_MSINTERNAL

BOOL
WINAPI
XOnlineTitleIdIsSameTitle(
    IN DWORD dwTitleID
    );

BOOL
WINAPI
XOnlineTitleIdIsSamePublisher(
    IN DWORD dwTitleID
    );

//
// Notification
//

typedef enum {
    XONLINE_NOTIFICATION_FRIEND_REQUEST             = 0,
    XONLINE_NOTIFICATION_GAME_INVITE                = 1,
    XONLINE_NOTIFICATION_NEW_GAME_INVITE            = 2,
    XONLINE_NOTIFICATION_GAME_INVITE_ANSWER         = 3,
    XONLINE_NOTIFICATION_NUM                        = 4
} XONLINE_NOTIFICATION_TYPE;

XBOXAPI
HRESULT
WINAPI
XOnlineNotificationSetState(
    IN DWORD dwUserIndex,
    IN DWORD dwStateFlags,
    IN XNKID sessionID,
    IN DWORD dwStateData,
    IN const BYTE *pbStateData
    );

XBOXAPI
BOOL
WINAPI
XOnlineGetNotification(
    IN DWORD dwUserIndex,
    IN XONLINE_NOTIFICATION_TYPE NotificationType
    );

//
// Special State flags for XOnlineGetNotificationEx
//
#define XONLINE_NOTIFICATION_STATE_FLAG_PENDING_SYNC          (0x80000000)
#define XONLINE_NOTIFICATION_STATE_FLAG_MORE_ITEMS            (0x00000001)
#define XONLINE_NOTIFICATION_STATE_FLAG_OVERFLOW_ITEMS        (0x00000002)

#pragma pack(push, 1)

typedef struct
{
    BYTE bMessageType;
    DWORD dwMessageID;
    DWORD dwNotifyFlags;
} XONLINE_NOTIFICATION_EX_INFO, *PXONLINE_NOTIFICATION_EX_INFO;

#pragma pack(pop)

XBOXAPI
BOOL
WINAPI
XOnlineGetNotificationEx(
    IN DWORD dwUserIndex,
    OUT PXONLINE_NOTIFICATION_EX_INFO pNotificationInfo,
    OUT DWORD *pdwStateFlags
    );


//
// Friends
//

#define XONLINE_FRIENDSTATE_FLAG_NONE                  0x00000000
#define XONLINE_FRIENDSTATE_FLAG_ONLINE                0x00000001
#define XONLINE_FRIENDSTATE_FLAG_PLAYING               0x00000002
//@@BEGIN_MSINTERNAL
#define XONLINE_FRIENDSTATE_FLAG_CLOAKED               0x00000004
//@@END_MSINTERNAL
#define XONLINE_FRIENDSTATE_FLAG_VOICE                 0x00000008
#define XONLINE_FRIENDSTATE_FLAG_JOINABLE              0x00000010
#define XONLINE_FRIENDSTATE_MASK_GUESTS                0x00000060
#define XONLINE_FRIENDSTATE_FLAG_RESERVED0             0x00000080
#define XONLINE_FRIENDSTATE_FLAG_JOINABLE_FRIENDS_ONLY 0x00000100
#define XONLINE_FRIENDSTATE_FLAG_PARTY_JOINABLE        0x00000200
#define XONLINE_FRIENDSTATE_FLAG_PARTY_JOINABLE_FRIENDS_ONLY 0x00000400
#define XONLINE_FRIENDSTATE_FLAG_PARTY_PLAYING               0x00000800
#define XONLINE_FRIENDSTATE_FLAG_VOICE_TV              0x02000000
//@@END_MSINTERNAL
#define XONLINE_FRIENDSTATE_FLAG_SENTINVITE            0x04000000
#define XONLINE_FRIENDSTATE_FLAG_RECEIVEDINVITE        0x08000000
#define XONLINE_FRIENDSTATE_FLAG_INVITEACCEPTED        0x10000000
#define XONLINE_FRIENDSTATE_FLAG_INVITEREJECTED        0x20000000
#define XONLINE_FRIENDSTATE_FLAG_SENTREQUEST           0x40000000
#define XONLINE_FRIENDSTATE_FLAG_RECEIVEDREQUEST       0x80000000

#define XONLINE_FRIENDSTATE_MASK_CONSOLE_TYPE          0x00007000
#define XONLINE_FRIENDSTATE_ENUM_CONSOLE_XBOX          0x00000000
#define XONLINE_FRIENDSTATE_ENUM_CONSOLE_XENON         0x00001000
#define XONLINE_FRIENDSTATE_ENUM_CONSOLE_WINPC         0x00002000
#define XONLINE_FRIENDSTATE_ENUM_CONSOLE_RSVD1         0x00003000
#define XONLINE_FRIENDSTATE_ENUM_CONSOLE_RSVD2         0x00004000
#define XONLINE_FRIENDSTATE_ENUM_CONSOLE_RSVD3         0x00005000
#define XONLINE_FRIENDSTATE_ENUM_CONSOLE_RSVD4         0x00006000
#define XONLINE_FRIENDSTATE_ENUM_CONSOLE_RSVD5         0x00007000

//@@BEGIN_MSINTERNAL
//
// Note: these must be kept in sync with the same list in
// xenon\main\private\genx\online\xon\xondefs.h:
//
//@@END_MSINTERNAL
#define XONLINE_FRIENDSTATE_ENUM_ONLINE            0x00000000
#define XONLINE_FRIENDSTATE_ENUM_AWAY              0x00010000
#define XONLINE_FRIENDSTATE_ENUM_BUSY              0x00020000
#define XONLINE_FRIENDSTATE_ENUM_WEB               0x00030000
#define XONLINE_FRIENDSTATE_MASK_USER_STATE        0x000F0000
//@@BEGIN_MSINTERNAL
#define XONLINE_FRIENDSTATE_ENUM_RESERVED2         0x00040000
#define XONLINE_FRIENDSTATE_ENUM_RESERVED3         0x00050000
#define XONLINE_FRIENDSTATE_ENUM_RESERVED4         0x00060000

#define XONLINE_FRIENDSTATE_MASK_PARTY_COUNTER     0x00300000

#define XONLINE_FRIENDSTATE_MASK_REQUESTFLAGS      (XONLINE_FRIENDSTATE_FLAG_RECEIVEDREQUEST | XONLINE_FRIENDSTATE_FLAG_SENTREQUEST)
#define XONLINE_FRIENDSTATE_MASK_CLIENTFLAGS       (XONLINE_FRIENDSTATE_MASK_REQUESTFLAGS | XONLINE_FRIENDSTATE_FLAG_INVITEREJECTED | XONLINE_FRIENDSTATE_FLAG_INVITEACCEPTED | XONLINE_FRIENDSTATE_FLAG_RECEIVEDINVITE | XONLINE_FRIENDSTATE_FLAG_SENTINVITE)
//@@END_MSINTERNAL
#define XOnlineGetGuests(dwState) ((dwState & XONLINE_FRIENDSTATE_MASK_GUESTS) >> 5)

typedef enum {
    XONLINE_REQUEST_NO = 0,
    XONLINE_REQUEST_YES = 1,
    XONLINE_REQUEST_BLOCK = 2
} XONLINE_REQUEST_ANSWER_TYPE;

typedef enum {
    XONLINE_GAMEINVITE_NO = 0,
    XONLINE_GAMEINVITE_YES = 1,
    XONLINE_GAMEINVITE_REMOVE = 2
} XONLINE_GAMEINVITE_ANSWER_TYPE;

#define MAX_FRIENDS         100
#define MAX_STATEDATA_SIZE  32
#define MAX_USERDATA_SIZE   0

#pragma pack(push, 1)
typedef struct _XONLINE_FRIEND {
    XUID                    xuid;
    CHAR                    szGamertag[XONLINE_GAMERTAG_SIZE];
    DWORD                   dwFriendState;
    FILETIME                gameinviteTime;
    XNKID                   sessionID;
    DWORD                   dwTitleID;
    BYTE                    StateDataSize;
    BYTE                    StateData[MAX_STATEDATA_SIZE];
    BYTE                    bReserved;
} XONLINE_FRIEND, *PXONLINE_FRIEND;
#pragma pack(pop)

typedef struct _XONLINE_ACCEPTED_GAMEINVITE{
    XONLINE_FRIEND InvitingFriend;
    XUID           xuidAcceptedFriend;
    FILETIME       InviteAcceptTime;
    XUID           xuidLogonUsers[XONLINE_MAX_LOGON_USERS];
} XONLINE_ACCEPTED_GAMEINVITE, *PXONLINE_ACCEPTED_GAMEINVITE;

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsStartup(
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsEnumerate(
    IN DWORD dwUserIndex,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsEnumerateFinish(
    IN XONLINETASK_HANDLE hTask
    );

XBOXAPI
DWORD
WINAPI
XOnlineFriendsGetLatest(
    IN DWORD dwUserIndex,
    IN DWORD dwFriendBufferCount,
    OUT PXONLINE_FRIEND pFriendBuffer
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsGetLatestByRange(
    IN DWORD dwUserIndex,
    IN DWORD dwRangeStart,
    IN OUT DWORD *pdwFriendBuffer,
    OUT PXONLINE_FRIEND pFriendBuffer,
    OUT DWORD *pdwFriendsBefore,
    OUT DWORD *pdwFriendsAfter
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsGetLatestByFocus(
    IN DWORD dwUserIndex,
    IN XUID xuidFriendFocus,
    IN DWORD dwBeforeFocus,
    IN OUT DWORD *pdwFriendBuffer,
    OUT PXONLINE_FRIEND pFriendBuffer,
    OUT DWORD *pdwFriendsBefore,
    OUT DWORD *pdwFriendsAfter
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsGetTitleName(
    IN DWORD dwTitleId,
    IN DWORD dwLanguage,
    IN DWORD dwMaxTitleNameChars,
    OUT LPWSTR lpTitleName
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsRemove(
    IN DWORD dwUserIndex,
    IN const XONLINE_FRIEND *pFriend
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsRequest(
    IN DWORD dwUserIndex,
    IN XUID xuidToUser
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsRequestEx(
    IN DWORD dwUserIndex,
    IN XUID xuidToUser,
    IN XONLINE_MSG_HANDLE hMsg,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsRequestByName(
    IN DWORD dwUserIndex,
    IN LPCSTR lpUserName,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsRequestByNameEx(
    IN DWORD dwUserIndex,
    IN LPCSTR lpUserName,
    IN XONLINE_MSG_HANDLE hMsg,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsGameInvite(
    IN DWORD dwUserIndex,
    IN XNKID SessionID,
    IN DWORD dwFriendListCount,
    IN const XONLINE_FRIEND *pToFriendList
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsRevokeGameInvite(
    IN DWORD dwUserIndex,
    IN XNKID SessionID,
    IN DWORD dwFriendListCount,
    IN const XONLINE_FRIEND *pToFriendList
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsAnswerRequest(
    IN DWORD dwUserIndex,
    IN const XONLINE_FRIEND *pToFriend,
    IN XONLINE_REQUEST_ANSWER_TYPE Answer
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsAnswerGameInvite(
    IN DWORD dwUserIndex,
    IN const XONLINE_FRIEND *pToFriend,
    IN XONLINE_GAMEINVITE_ANSWER_TYPE Answer
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsJoinGame(
    IN DWORD dwUserIndex,
    IN const XONLINE_FRIEND *pToFriend
    );

XBOXAPI
HRESULT
WINAPI
XOnlineFriendsGetAcceptedGameInvite(
    OUT PXONLINE_ACCEPTED_GAMEINVITE pAcceptedGameInvite
    );

//@@BEGIN_MSINTERNAL

XBOXAPI
HRESULT
WINAPI
_XOnlineReadAcceptedGameInvite(
    OUT PXONLINE_ACCEPTED_GAMEINVITE pAcceptedGameInvite
    );

//@@END_MSINTERNAL

//
// Mute List
//

#define MAX_MUTELISTUSERS      250


typedef struct _XONLINE_MUTELISTUSER {
    XUID                    xuid;
    DWORD                   dwReserved;
} XONLINE_MUTELISTUSER, *PXONLINE_MUTELISTUSER;

XBOXAPI
HRESULT
WINAPI
XOnlineMutelistGet(
    IN DWORD dwUserIndex,
    IN DWORD dwMutelistUserBufferCount,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask,
    OUT PXONLINE_MUTELISTUSER pMutelistUsersBuffer,
    OUT DWORD *pdwNumMustlistUsers
    );

XBOXAPI
HRESULT
WINAPI
XOnlineMutelistStartup(
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineMutelistAdd(
    IN DWORD dwUserIndex,
    IN XUID xUserID
    );

XBOXAPI
HRESULT
WINAPI
XOnlineMutelistRemove(
    IN DWORD dwUserIndex,
    IN XUID xUserID
    );



//
// XOnline Nicknames
//

#define XONLINE_MAX_NICKNAME_SIZE 63

XBOXAPI
HRESULT
WINAPI
XOnlineVerifyNickname(
    IN LPCWSTR lpNickname,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


//
// XOnline Feedback
//

typedef enum {
    XONLINE_FEEDBACK_NEG_NICKNAME,
    XONLINE_FEEDBACK_NEG_GAMEPLAY,
    XONLINE_FEEDBACK_NEG_SCREAMING,
    XONLINE_FEEDBACK_NEG_HARASSMENT,
    XONLINE_FEEDBACK_NEG_LEWDNESS,
    XONLINE_FEEDBACK_POS_ATTITUDE,
    XONLINE_FEEDBACK_POS_SESSION,
    XONLINE_FEEDBACK_POS_STATS_ATTACHMENT,
    XONLINE_FEEDBACK_NEG_STATS_ATTACHMENT,
    XONLINE_FEEDBACK_NEG_STATS_ATTACHMENT_CHEATING,
    XONLINE_FEEDBACK_NEG_MESSAGE_INAPPROPRIATE,
    XONLINE_FEEDBACK_NEG_MESSAGE_SPAM,
    XONLINE_FEEDBACK_NEG_TEAM_NAME,
    XONLINE_FEEDBACK_NEG_TEAM_MOTTO,
    XONLINE_FEEDBACK_NEG_TEAM_CONTENT,
    XONLINE_FEEDBACK_NEG_TEAM_DESCRIPTION,
    XONLINE_FEEDBACK_NEG_TEAM_URL,
    XONLINE_FEEDBACK_NEG_COMPETITION_NAME,
    XONLINE_FEEDBACK_NEG_COMPETITION_MOTTO,
    XONLINE_FEEDBACK_NEG_COMPETITION_CONTENT,

    // Add new public types here

    NUM_XONLINE_FEEDBACK_TYPES,

//@@BEGIN_MSINTERNAL

    NUM_XONLINE_FEEDBACK_MIN_SERVICE_TYPE = 254,

    // Add new private service types here
    //  and decrement NUM_XONLINE_FEEDBACK_MIN_SERVICE_TYPE,

    XONLINE_FEEDBACK_DATA_MACHINE = 255

//@@END_MSINTERNAL

} XONLINE_FEEDBACK_TYPE;

typedef struct
{
    LPCWSTR lpStringParam;
} XONLINE_FEEDBACK_PARAMS, *PXONLINE_FEEDBACK_PARAMS;

XBOXAPI
HRESULT
WINAPI
XOnlineFeedbackSend(
    IN DWORD dwUserIndex,
    IN XUID xTargetUser,
    IN XONLINE_FEEDBACK_TYPE FeedbackType,
    IN const XONLINE_FEEDBACK_PARAMS *pParams,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


//
// String service
//

XBOXAPI
HRESULT
WINAPI
XOnlineStringVerify(
    IN WORD wNumStrings,
    IN LPCWSTR* ppwStrings,
    IN DWORD dwLanguage,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStringVerifyGetResults(
    IN XONLINETASK_HANDLE hTask,
    IN WORD wNumResults,
    IN OUT HRESULT *pResults
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStringLookupEx(
    IN DWORD dwTitleID,
    IN WORD wNumStringIDs,
    IN DWORD *pdwStringIDs,
    IN DWORD dwLanguage,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

#define XOnlineStringLookup(wNumStringIDs, pdwStringIDs, dwLanguage, hWorkEvent, phTask) \
            XOnlineStringLookupEx(0, wNumStringIDs, pdwStringIDs, dwLanguage, hWorkEvent, phTask)

XBOXAPI
HRESULT
WINAPI
XOnlineStringLookupGetResults(
    IN XONLINETASK_HANDLE hTask,
    IN OUT BYTE *pbBuffer,
    IN OUT DWORD *pdwBufferSize,
    IN OUT WCHAR **ppwszStrings,
    IN OUT WORD *pwNumStrings
    );



//
// Query service
//

#define XENTITY_ID ULONGLONG

#define XONLINE_QUERY_MAX_ATTRIBUTES                   255
#define XONLINE_QUERY_MAX_STRING_ATTRIBUTE_LEN         400
#define XONLINE_QUERY_MAX_BLOB_ATTRIBUTE_LEN           800
#define XONLINE_QUERY_MAX_PAGE                         255
#define XONLINE_QUERY_MAX_PAGE_SIZE                    255
#define XONLINE_QUERY_MAX_FIND_NUM_ENTITYIDS            10
#define X_ATTRIBUTE_DATATYPE_ENTITY_ID                  X_ATTRIBUTE_DATATYPE_INTEGER


XBOXAPI
HRESULT
WINAPI
XOnlineQueryAdd(
    IN DWORD dwUserIndex,
    IN ULONGLONG qwTeamId,
    IN DWORD dwDatasetId,
    IN DWORD dwNumAttributes,
    IN const XONLINE_ATTRIBUTE *pAttributes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineQueryAddGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT XENTITY_ID *pEntityId
    );


XBOXAPI
HRESULT
WINAPI
XOnlineQueryUpdate(
    IN DWORD dwUserIndex,
    IN ULONGLONG qwTeamId,
    IN DWORD dwDatasetId,
    IN DWORD dwProcIndex,
    IN DWORD dwNumAttributes,
    IN const XONLINE_ATTRIBUTE *pAttributes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
XOnlineQueryUpdateId(
    IN DWORD dwUserIndex,
    IN ULONGLONG qwTeamId,
    IN DWORD dwDatasetId,
    IN DWORD dwProcIndex,
    IN XENTITY_ID entityId,
    IN DWORD dwNumAttributes,
    IN const XONLINE_ATTRIBUTE *pAttributes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
DWORD
WINAPI
XOnlineQueryGetResultsBufferSize(
    IN DWORD dwNumResults,
    IN DWORD dwNumSpecs,
    IN const XONLINE_ATTRIBUTE_SPEC *pSpecs
    );

XBOXAPI
HRESULT
WINAPI
XOnlineQuerySearch(
    IN DWORD dwDatasetId,
    IN DWORD dwProcIndex,
    IN DWORD dwPage,
    IN DWORD dwResultsPerPage,
    IN DWORD dwNumResultSpecs,
    IN const XONLINE_ATTRIBUTE_SPEC *pAttributeSpecs,
    IN DWORD dwNumAttributes,
    IN const XONLINE_ATTRIBUTE *pAttributes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
XOnlineQuerySearchGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT DWORD *pdwTotalResults,
    OUT DWORD *pdwReturnedResults,
    IN OUT DWORD *pdwResultsSize,
    OUT PBYTE pbResults
    );


XBOXAPI
HRESULT
WINAPI
XOnlineQueryFindFromIds(
    IN DWORD dwDatasetId,
    IN DWORD dwProcIndex,
    IN DWORD dwNumResultSpecs,
    IN const XONLINE_ATTRIBUTE_SPEC *pAttributeSpecs,
    IN DWORD dwNumEntityIds,
    IN const XENTITY_ID *pEntityIds,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
XOnlineQueryFindFromIdsGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT DWORD *pdwReturnedResults,
    OUT PVOID pResults
    );


XBOXAPI
HRESULT
WINAPI
XOnlineQueryRemove(
    IN DWORD dwUserIndex,
    IN ULONGLONG qwTeamId,
    IN DWORD dwDatasetId,
    IN DWORD dwProcIndex,
    IN DWORD dwNumAttributes,
    IN const XONLINE_ATTRIBUTE *pAttributes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
XOnlineQueryRemoveId(
    IN DWORD dwUserIndex,
    IN ULONGLONG qwTeamId,
    IN DWORD dwDatasetId,
    IN XENTITY_ID entityId,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
XOnlineQuerySelect(
    IN DWORD dwUserIndex,
    IN ULONGLONG qwTeamId,
    IN DWORD dwDatasetId,
    IN XENTITY_ID entityId,
    IN DWORD dwAction,
    IN DWORD dwNumAttributes,
    IN const XONLINE_ATTRIBUTE *pAttributes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


//
// Peer gaming
//

#define XONLINE_ACCEPTED_GAMEINVITE_EXPIRATION_INTERVAL     (15 * 60) // seconds

typedef enum {
    XONLINE_PEER_ANSWER_NO,
    XONLINE_PEER_ANSWER_YES,
    XONLINE_PEER_ANSWER_NEVER
} XONLINE_PEER_ANSWER_TYPE;

typedef struct _PXONLINE_PEER_SESSION_RESULTS {
    XUID   xuid;
    DWORD  dwTitleID;
    DWORD  dwTitleVersion;
    DWORD  dwTitleRegion;
    XNADDR xnaddr;
    XNKID  xkid;
    XNKEY  xnkey;
} XONLINE_PEER_SESSION_RESULTS, *PXONLINE_PEER_SESSION_RESULTS;

typedef struct _XONLINE_GAMEINVITE_ANSWER_INFO{
    XUID     xuidInvitingUser;
    CHAR     szInvitingUserGamertag[XONLINE_GAMERTAG_SIZE];
    DWORD    dwTitleID;
    XNKID    SessionID;
    FILETIME GameInviteTime;
} XONLINE_GAMEINVITE_ANSWER_INFO, *PXONLINE_GAMEINVITE_ANSWER_INFO;

typedef struct _XONLINE_LATEST_ACCEPTED_GAMEINVITE{
    XUID     xuidAcceptedUser;
    XUID     xuidInvitingUser;
    CHAR     szInvitingUserGamertag[XONLINE_GAMERTAG_SIZE];
    XNKID    SessionID;
    FILETIME InviteAcceptTime;
    XUID     xuidLogonUsers[XONLINE_MAX_LOGON_USERS];
} XONLINE_LATEST_ACCEPTED_GAMEINVITE, *PXONLINE_LATEST_ACCEPTED_GAMEINVITE;

typedef struct _XONLINE_GAME_JOIN_INFO{
    XUID  xuidJoinedUser;
    CHAR  szJoinedUserGamertag[XONLINE_GAMERTAG_SIZE];
    DWORD dwTitleID;
    XNKID SessionID;
} XONLINE_GAME_JOIN_INFO, *PXONLINE_GAME_JOIN_INFO;


XBOXAPI
HRESULT
WINAPI
XOnlineGetSession(
    OUT XNADDR *pxnaddr,
    OUT XNKID *pxnkid,
    OUT XNKEY *pxnkey
    );

XBOXAPI
HRESULT
WINAPI
XOnlineGetUserSession(
    IN DWORD dwUserIndex,
    IN XUID xuidPeer,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask,
    OUT PXONLINE_PEER_SESSION_RESULTS pResults
    );

XBOXAPI
HRESULT
WINAPI
XOnlineGameInviteSend(
    IN DWORD dwUserIndex,
    IN DWORD dwPeerCount,
    IN const XUID *pxuidPeersToInvite,
    IN XNKID SessionID,
    IN DWORD dwFlags,
    IN XONLINE_MSG_HANDLE hMsg,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineGameInviteAnswer(
    IN DWORD dwUserIndex,
    IN const XONLINE_GAMEINVITE_ANSWER_INFO *pGameInviteAnswerInfo,
    IN XONLINE_PEER_ANSWER_TYPE GameInviteAnswer,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineGameInviteRevoke(
    IN DWORD dwUserIndex,
    IN DWORD dwPeerCount,
    IN const XUID *pxuidPeersToRevoke,
    IN XNKID SessionID,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineGameInviteGetLatestAccepted(
    OUT XONLINE_LATEST_ACCEPTED_GAMEINVITE *pLatestAcceptedGameInvite
    );

XBOXAPI
HRESULT
WINAPI
XOnlineGameJoin(
    IN DWORD dwUserIndex,
    IN const XONLINE_GAME_JOIN_INFO *pGameJoinInfo
    );



//@@BEGIN_MSINTERNAL
//@@END_CLIENTONLY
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
//@@BEGIN_CLIENTONLY
//@@END_MSINTERNAL

//
// Team/Team Member structure flags
//

#define XONLINE_TEAM_MSG_RECRUIT                0x00000001
#define XONLINE_TEAM_MSG_GAME_INVITE            0x00000002
#define XONLINE_TEAM_MEMBER_RECRUITED           0x00000004

//
// XOnlineTeamMembersEnumerate flags
//

#define XONLINE_TEAM_SHOW_RECRUITS              0x00000001

typedef enum {
    XONLINE_TEAM_DELETE                    = 0x00000001,
    XONLINE_TEAM_MODIFY_DATA               = 0x00000002,
    XONLINE_TEAM_MODIFY_MEMBER_PERMISSIONS = 0x00000004,
    XONLINE_TEAM_DELETE_MEMBER             = 0x00000008,
    XONLINE_TEAM_RECRUIT_MEMBERS           = 0x00000010,

    XONLINE_TEAM_LIVE_PERMISSIONS_FORCE_DWORD = 0xFFFFFFFF
} XONLINE_TEAM_LIVE_PERMISSIONS;

#pragma pack(push, 1)
typedef struct _XONLINE_TEAM_PROPERTIES {
    WCHAR    wszTeamName[XONLINE_MAX_TEAM_NAME_SIZE];
    WCHAR    wszDescription[XONLINE_MAX_TEAM_DESCRIPTION_SIZE];
    WCHAR    wszMotto[XONLINE_MAX_TEAM_MOTTO_SIZE];
    WCHAR    wszURL[XONLINE_MAX_TEAM_URL_SIZE];
    WORD     TeamDataSize;
    BYTE     TeamData[XONLINE_MAX_TEAM_DATA_SIZE];
} XONLINE_TEAM_PROPERTIES, *PXONLINE_TEAM_PROPERTIES;

typedef struct _XONLINE_TEAM {
    XUID     xuidTeam;
    XONLINE_TEAM_PROPERTIES TeamProperties;
    DWORD    dwFlags; // XONLINE_TEAM_MSG_* combinations
    FILETIME CreationTime;
    DWORD    dwMemberCount;
} XONLINE_TEAM, *PXONLINE_TEAM;

typedef struct _XONLINE_TEAM_MEMBER_PROPERTIES {
  DWORD    dwPrivileges;
  WORD     TeamMemberDataSize;
  BYTE     TeamMemberData[XONLINE_MAX_TEAM_MEMBER_DATA_SIZE];
} XONLINE_TEAM_MEMBER_PROPERTIES, *PXONLINE_TEAM_MEMBER_PROPERTIES;

typedef struct _XONLINE_TEAM_MEMBER {
    XUID                 xuidTeamMember;
    CHAR                 szGamertag[XONLINE_GAMERTAG_SIZE];
    XONLINE_TEAM_MEMBER_PROPERTIES TeamMemberProperties;
    DWORD                dwFlags; // XONLINE_TEAM_MSG_* combinations
    FILETIME             JoinDate;
} XONLINE_TEAM_MEMBER, *PXONLINE_TEAM_MEMBER;
#pragma pack(pop)

//
// Teams Managing
//

XBOXAPI
HRESULT
WINAPI
XOnlineTeamCreate(
    IN DWORD dwUserIndex,
    IN const XONLINE_TEAM_PROPERTIES *pTeamProperties,
    IN const XONLINE_TEAM_MEMBER_PROPERTIES *pFirstTeamMemberProperties,
    IN DWORD dwMaxTeamMemberCount,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamCreateGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT XONLINE_TEAM *pTeam
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamSetProperties(
    IN DWORD dwUserIndex,
    IN XUID xuidTeam,
    IN const XONLINE_TEAM_PROPERTIES *pTeamProperties,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamDelete(
    IN DWORD dwUserIndex,
    IN XUID xuidTeam,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamMemberSetProperties(
    IN DWORD dwUserIndex,
    IN XUID xuidTeam,
    IN XUID xuidTeamMember,
    IN const XONLINE_TEAM_MEMBER_PROPERTIES *pTeamMemberProperties,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamMemberRemove(
    IN DWORD dwUserIndex,
    IN XUID xuidTeam,
    IN XUID xuidTeamMember,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamMemberRecruit(
    IN DWORD dwUserIndex,
    IN XUID xuidTeam,
    IN XUID xuidPeer,
    IN const XONLINE_TEAM_MEMBER_PROPERTIES *pPeerTeamMemberInfo,
    IN XONLINE_MSG_HANDLE hMsg,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamMemberRecruitByName(
    IN DWORD dwUserIndex,
    IN XUID xuidTeam,
    IN LPCSTR lpPeerName,
    IN const XONLINE_TEAM_MEMBER_PROPERTIES *pPeerTeamMemberInfo,
    IN XONLINE_MSG_HANDLE hMsg,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamMemberAnswerRecruit(
    IN DWORD dwUserIndex,
    IN XUID xuidTeam,
    IN XONLINE_PEER_ANSWER_TYPE RecruitAnswer,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

//
// Teams Listing
//

XBOXAPI
HRESULT
WINAPI
XOnlineTeamEnumerate(
    IN DWORD dwUserIndex,
    IN DWORD dwTeamCount,
    IN const XUID *pxuidTeams,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamEnumerateByUserXUID(
    IN DWORD dwUserIndex,
    IN XUID xuidUser,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamEnumerateGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT DWORD *pdwTeamCount,
    OUT XUID *pxuidTeams
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamGetDetails(
    IN XONLINETASK_HANDLE hTask,
    IN XUID xuidTeam,
    OUT XONLINE_TEAM *pTeamInfo
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamMembersEnumerate(
    IN DWORD dwUserIndex,
    IN XUID xuidTeam,
    IN DWORD dwFlags,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamMembersEnumerateGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT DWORD *pdwTeamMemberCount,
    OUT XUID *pxuidTeamMembers
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamMemberGetDetails(
    IN XONLINETASK_HANDLE hTask,
    IN XUID xuidTeamMember,
    OUT XONLINE_TEAM_MEMBER *pTeamMemberInfo
    );

XBOXAPI
HRESULT
WINAPI
XOnlineTeamSetFamilyTitleID(
    IN DWORD dwTitleID
    );

//
// Presence
//

#define XONLINE_MAX_PRESENCE_USERS_COUNT                1000

#define XONLINE_PRESENCE_FLAG_NONE                      XONLINE_FRIENDSTATE_FLAG_NONE
#define XONLINE_PRESENCE_FLAG_ONLINE                    XONLINE_FRIENDSTATE_FLAG_ONLINE
#define XONLINE_PRESENCE_FLAG_PLAYING                   XONLINE_FRIENDSTATE_FLAG_PLAYING
//@@BEGIN_MSINTERNAL
#define XONLINE_PRESENCE_FLAG_CLOAKED                   XONLINE_FRIENDSTATE_FLAG_CLOAKED
//@@END_MSINTERNAL
#define XONLINE_PRESENCE_FLAG_VOICE                     XONLINE_FRIENDSTATE_FLAG_VOICE
#define XONLINE_PRESENCE_FLAG_JOINABLE                  XONLINE_FRIENDSTATE_FLAG_JOINABLE
#define XONLINE_PRESENCE_MASK_GUESTS                    XONLINE_FRIENDSTATE_MASK_GUESTS
#define XONLINE_PRESENCE_FLAG_RECEIVEDINVITE            XONLINE_FRIENDSTATE_FLAG_RECEIVEDINVITE
#define XONLINE_PRESENCE_FLAG_RECEIVEDREQUEST           XONLINE_FRIENDSTATE_FLAG_RECEIVEDREQUEST

#define XONLINE_PRESENCE_MASK_CONSOLE_TYPE              XONLINE_FRIENDSTATE_MASK_CONSOLE_TYPE

//@@BEGIN_MSINTERNAL
#define XONLINE_PRESENCE_FLAG_RESERVED0                 XONLINE_FRIENDSTATE_FLAG_RESERVED0
#define XONLINE_PRESENCE_FLAG_SENTINVITE                XONLINE_FRIENDSTATE_FLAG_SENTINVITE
#define XONLINE_PRESENCE_FLAG_INVITEACCEPTED            XONLINE_FRIENDSTATE_FLAG_INVITEACCEPTED
#define XONLINE_PRESENCE_FLAG_INVITEREJECTED            XONLINE_FRIENDSTATE_FLAG_INVITEREJECTED
#define XONLINE_PRESENCE_FLAG_SENTREQUEST               XONLINE_FRIENDSTATE_FLAG_SENTREQUEST
#define XONLINE_PRESENCE_FLAG_VOICE_TV                  XONLINE_FRIENDSTATE_FLAG_VOICE_TV

#define XONLINE_PRESENCE_MASK_REQUESTFLAGS      (XONLINE_PRESENCE_FLAG_RECEIVEDREQUEST | XONLINE_PRESENCE_FLAG_SENTREQUEST)
#define XONLINE_PRESENCE_MASK_CLIENTFLAGS       (XONLINE_PRESENCE_MASK_REQUESTFLAGS | XONLINE_PRESENCE_FLAG_INVITEREJECTED | XONLINE_PRESENCE_FLAG_INVITEACCEPTED | XONLINE_PRESENCE_FLAG_RECEIVEDINVITE | XONLINE_PRESENCE_FLAG_SENTINVITE)
//@@END_MSINTERNAL

#pragma pack(push, 1)
typedef struct _XONLINE_PRESENCE {
    XUID     xuid;
    DWORD    dwUserState;
    XNKID    SessionID;
    DWORD    dwTitleID;
    BYTE     StateDataSize;
    BYTE     StateData[MAX_STATEDATA_SIZE];
} XONLINE_PRESENCE, *PXONLINE_PRESENCE;
#pragma pack(pop)

XBOXAPI
HRESULT
WINAPI
XOnlinePresenceInit(
    IN DWORD dwUserIndex,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlinePresenceAdd(
    IN XONLINETASK_HANDLE hTask,
    IN DWORD dwGroupID,
    IN DWORD dwUserCount,
    IN XUID *pxuidUsers
    );

XBOXAPI
HRESULT
WINAPI
XOnlinePresenceClear(
    IN XONLINETASK_HANDLE hTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlinePresenceSubmit(
    IN XONLINETASK_HANDLE hTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlinePresenceGetLatest(
    IN XONLINETASK_HANDLE hTask,
    IN DWORD dwGroupID,
    IN DWORD dwUserPresenceBufferCount,
    OUT XONLINE_PRESENCE *pUserPresence
    );

XBOXAPI
HRESULT
WINAPI
XOnlinePresenceGetTitleName(
    IN XONLINETASK_HANDLE hTask,
    IN DWORD dwTitleID,
    IN DWORD dwLanguage,
    IN DWORD dwTitleNameSize,
    OUT LPWSTR wszTitleName
    );


//
// Statistics
//

#define XONLINE_STAT_MAX_SPECS_IN_WRITE_REQUEST 20
#define XONLINE_STAT_MAX_STATS_IN_SPEC          64
#define XONLINE_STAT_MAX_NICKNAME_LENGTH        32
#define XONLINE_STAT_MAX_PROCEDURE_COUNT        100
#define XONLINE_STAT_MAX_MEMBERS_IN_UNIT        4
#define XONLINE_STAT_MAX_UNITS                  100
#define XONLINE_STAT_MAX_PARAM_COUNT            256
#define XONLINE_STAT_MAX_NUM_UNIT_READ_SPECS    5

#define XONLINE_STAT_RANK                       ((WORD)0xFFFF)
#define XONLINE_STAT_RATING                     ((WORD)0xFFFE)
#define XONLINE_STAT_NICKNAME                   ((WORD)0xFFFD)
#define XONLINE_STAT_LEADERBOARD_SIZE           ((WORD)0xFFFC)
#define XONLINE_STAT_ATTACHMENT_PATH            ((WORD)0xFFFB)
#define XONLINE_STAT_ATTACHMENT_SIZE            ((WORD)0xFFFA)
#define XONLINE_STAT_UNIT_ACTIVITY_COUNTER      ((WORD)0xFFF9)
#define XONLINE_STAT_UNIT_LAST_ACTIVITY_DATE    ((WORD)0xFFF8)

#define XONLINE_STAT_COMPTYPE_EQUAL             1 // if the current stored stat value equals the specified value
#define XONLINE_STAT_COMPTYPE_GREATER           2 // if the current stored stat value is greater than the specified value
#define XONLINE_STAT_COMPTYPE_GREATER_OR_EQUAL  3 // if the current stored stat value is greater than or equal to the specified value
#define XONLINE_STAT_COMPTYPE_LESS              4 // if the current stored stat value is less than the specified value
#define XONLINE_STAT_COMPTYPE_LESS_OR_EQUAL     5 // if the current stored stat value is less than or equal to the specified value
#define XONLINE_STAT_COMPTYPE_EXISTS            6 // if the current stored stat value exists (specified value is ignored)
#define XONLINE_STAT_COMPTYPE_NOT_EXISTS        7 // if the current stored stat value does not exist (specified value is ignored)
#define XONLINE_STAT_COMPTYPE_NOT_EQUAL         8 // if the current stored stat value does not equal the specified value

#define XONLINE_STAT_PROCID_UPDATE_REPLACE          0x8001 // use XONLINE_STAT_UPDATE structure
#define XONLINE_STAT_PROCID_UPDATE_REPLACE_UNIT     0x8002 // use XONLINE_STAT_UPDATE_UNIT structure
#define XONLINE_STAT_PROCID_UPDATE_INCREMENT        0x8003 // use XONLINE_STAT_UPDATE structure
#define XONLINE_STAT_PROCID_UPDATE_INCREMENT_UNIT   0x8004 // use XONLINE_STAT_UPDATE_UNIT structure
#define XONLINE_STAT_PROCID_ELO                     0x8005 // use XONLINE_STAT_ELO structure
#define XONLINE_STAT_PROCID_ELO_UNIT                0x8006 // use XONLINE_STAT_ELO_UNIT structure
#define XONLINE_STAT_PROCID_CONDITIONAL             0x8007 // use XONLINE_STAT_CONDITIONAL structure
#define XONLINE_STAT_PROCID_CONDITIONAL_UNIT        0x8008 // use XONLINE_STAT_CONDITIONAL_UNIT structure
// All other procedure IDs are custom and use the XONLINE_STAT_CUSTOM structure

typedef enum _XONLINE_STAT_TYPE {
    XONLINE_STAT_NONE,
    XONLINE_STAT_LONG,
    XONLINE_STAT_LONGLONG,
    XONLINE_STAT_DOUBLE,
    XONLINE_STAT_LPCWSTR
} XONLINE_STAT_TYPE;

typedef enum _XONLINE_STAT_PARAM_TYPE {
    XONLINE_STAT_PARAM_NONE,
    XONLINE_STAT_PARAM_BYTE,
    XONLINE_STAT_PARAM_WORD,
    XONLINE_STAT_PARAM_LONG,
    XONLINE_STAT_PARAM_LONGLONG,
    XONLINE_STAT_PARAM_DOUBLE,
    XONLINE_STAT_PARAM_LPCWSTR,
    XONLINE_STAT_PARAM_XUID
} XONLINE_STAT_PARAM_TYPE;

typedef enum _XONLINE_STAT_SORTORDER {
    XONLINE_STAT_SORTORDER_LASTACTIVITY,
    XONLINE_STAT_SORTORDER_RATING
} XONLINE_STAT_SORTORDER;

typedef struct _XONLINE_STAT {
    WORD wID;
    XONLINE_STAT_TYPE type;
    union {
        LONG     lValue;
        LONGLONG llValue;
        double   dValue;
        LPCWSTR  lpString;
    };
} XONLINE_STAT, *PXONLINE_STAT;

typedef struct _XONLINE_STAT_SPEC {
    XUID          xuidUser;
    DWORD         dwLeaderBoardID;
    DWORD         dwNumStats;
    PXONLINE_STAT pStats;
} XONLINE_STAT_SPEC, *PXONLINE_STAT_SPEC;

typedef struct _XONLINE_STAT_SPEC_UNIT {
    DWORD         dwLeaderBoardID;
    DWORD         dwNumStats;
    PXONLINE_STAT pStats;
} XONLINE_STAT_SPEC_UNIT, *PXONLINE_STAT_SPEC_UNIT;

typedef struct _XONLINE_STAT_USER {
    XUID xuidUser;
    union {
        CHAR  szGamertag[XONLINE_GAMERTAG_SIZE];
        WCHAR wszTeamName[XONLINE_MAX_TEAM_NAME_SIZE];
    };
} XONLINE_STAT_USER, *PXONLINE_STAT_USER;

typedef struct _XONLINE_STAT_NAME {
    union
    {
        CHAR  szGamertag[XONLINE_GAMERTAG_SIZE];
        WCHAR wszTeamName[XONLINE_MAX_TEAM_NAME_SIZE];
    };
} XONLINE_STAT_NAME, *PXONLINE_STAT_NAME;

typedef struct _XONLINE_STAT_UNIT {
    XUID               xuidUnitMembers[XONLINE_STAT_MAX_MEMBERS_IN_UNIT];
    XONLINE_STAT_NAME  UnitMemberNames[XONLINE_STAT_MAX_MEMBERS_IN_UNIT];
} XONLINE_STAT_UNIT, *PXONLINE_STAT_UNIT;

#pragma pack(push, 1)

typedef struct {
    DWORD     dwLeaderboardIndex;
    ULONGLONG qwUserPuid;
} XONLINE_STAT_ATTACHMENT_REFERENCE, *PXONLINE_STAT_ATTACHMENT_REFERENCE;

#pragma pack(pop)

typedef struct _XONLINE_STAT_CUSTOM_PARAM {
    XONLINE_STAT_PARAM_TYPE type;
    union {
        BYTE     bValue;
        WORD     wValue;
        LONG     lValue;
        LONGLONG llValue;
        double   dValue;
        LPCWSTR  lpString;
        XUID     xuidValue;
    };
} XONLINE_STAT_CUSTOM_PARAM, *PXONLINE_STAT_CUSTOM_PARAM;

typedef struct _XONLINE_STAT_UPDATE {
    XUID          xuid;
    DWORD         dwLeaderBoardID;
    DWORD         dwConditionalIndex; // one-based index of XONLINE_STAT_CONDITIONAL procedure that determines whether this update occurs, or 0 if always updated
    DWORD         dwNumStats;
    PXONLINE_STAT pStats;
} XONLINE_STAT_UPDATE, *PXONLINE_STAT_UPDATE;

typedef struct _XONLINE_STAT_UPDATE_UNIT {
    XUID          xuidUnitMembers[XONLINE_STAT_MAX_MEMBERS_IN_UNIT];
    DWORD         dwLeaderBoardID;
    DWORD         dwConditionalUnitIndex; // one-based index of XONLINE_STAT_CONDITIONAL_UNIT procedure that determines whether this update occurs, or 0 if always updated
    DWORD         dwNumStats;
    PXONLINE_STAT pStats;
} XONLINE_STAT_UPDATE_UNIT, *PXONLINE_STAT_UPDATE_UNIT;

typedef struct _XONLINE_STAT_CONDITIONAL {
    XUID         xuid;
    DWORD        dwLeaderBoardID;
    BYTE         bComparisonType;
    XONLINE_STAT StatToCompare;
} XONLINE_STAT_CONDITIONAL, *PXONLINE_STAT_CONDITIONAL;

typedef struct _XONLINE_STAT_CONDITIONAL_UNIT {
    XUID         xuidUnitMembers[XONLINE_STAT_MAX_MEMBERS_IN_UNIT];
    DWORD        dwLeaderBoardID;
    BYTE         bComparisonType;
    XONLINE_STAT StatToCompare;
} XONLINE_STAT_CONDITIONAL_UNIT, *PXONLINE_STAT_CONDITIONAL_UNIT;

typedef struct _XONLINE_STAT_ELO {
    XUID   xuid1;
    XUID   xuid2;
    DWORD  dwLeaderBoardID;
    DWORD  dwConditionalIndex; // one-based index of XONLINE_STAT_CONDITIONAL procedure that determines whether this update occurs, or 0 if always updated
    double W;
    double C1;
    double C2;
} XONLINE_STAT_ELO, *PXONLINE_STAT_ELO;

typedef struct _XONLINE_STAT_ELO_UNIT {
    XUID   xuidUnit1Members[XONLINE_STAT_MAX_MEMBERS_IN_UNIT];
    XUID   xuidUnit2Members[XONLINE_STAT_MAX_MEMBERS_IN_UNIT];
    DWORD  dwLeaderBoardID;
    DWORD  dwConditionalUnitIndex; // one-based index of XONLINE_STAT_CONDITIONAL_UNIT procedure that determines whether this update occurs, or 0 if always updated
    double W;
    double C1;
    double C2;
} XONLINE_STAT_ELO_UNIT, *PXONLINE_STAT_ELO_UNIT;

typedef struct _XONLINE_STAT_CUSTOM {
    DWORD                       dwNumParams;
    XONLINE_STAT_CUSTOM_PARAM *pParams;
} XONLINE_STAT_CUSTOM, *PXONLINE_STAT_CUSTOM;

typedef struct _XONLINE_STAT_PROC {
    WORD wProcedureID;
    union {
        XONLINE_STAT_UPDATE              Update;
        XONLINE_STAT_UPDATE_UNIT         UpdateUnit;
        XONLINE_STAT_CONDITIONAL         Conditional;
        XONLINE_STAT_CONDITIONAL_UNIT    ConditionalUnit;
        XONLINE_STAT_ELO                 Elo;
        XONLINE_STAT_ELO_UNIT            EloUnit;
        XONLINE_STAT_CUSTOM              Custom;
    };
} XONLINE_STAT_PROC, *PXONLINE_STAT_PROC;


XBOXAPI
HRESULT
WINAPI
XOnlineStatWrite(
    IN DWORD dwNumStatSpecs,
    IN const XONLINE_STAT_SPEC *pStatSpecs,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStatWriteEx(
    IN DWORD dwNumStatProcs,
    IN const XONLINE_STAT_PROC *pStatProcs,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStatWriteGetResult(
    IN XONLINETASK_HANDLE hTask,
    OUT HANDLE *phServerFileReference,
    OUT PXONLINE_STAT_ATTACHMENT_REFERENCE *prgReferences,
    OUT DWORD *pdwReferences
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStatRead(
    IN DWORD dwNumStatSpecs,
    IN const XONLINE_STAT_SPEC *pStatSpecs,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStatReadGetResult(
    IN XONLINETASK_HANDLE hTask,
    IN DWORD dwNumStatSpecs,
    OUT PXONLINE_STAT_SPEC pStatSpecs,
    IN DWORD dwExtraBufferSize,
    IN OUT BYTE *pExtraBuffer
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStatUnitRead(
    IN const XUID *pxuidUnitMembers,
    IN DWORD dwNumStatSpecUnits,
    IN const XONLINE_STAT_SPEC_UNIT *pStatSpecUnits,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStatUnitReadGetResult(
    IN XONLINETASK_HANDLE hTask,
    IN DWORD dwNumStatSpecUnits,
    OUT XONLINE_STAT_SPEC_UNIT *pStatSpecUnits
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStatLeaderEnumerate(
    IN const XUID *pxuidPagePivot,
    IN DWORD dwPageStart,
    IN DWORD dwPageSize,
    IN DWORD dwLeaderboardID,
    IN DWORD dwNumStatsPerUser,
    IN const WORD *pStatsPerUser,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStatLeaderEnumerateGetResults(
    IN XONLINETASK_HANDLE hTask,
    IN DWORD dwUserCount,
    OUT PXONLINE_STAT_USER pUsers,
    IN DWORD dwStatCount,
    OUT PXONLINE_STAT pStats,
    OUT DWORD *pdwLeaderboardSize,
    OUT DWORD *pdwReturnedResults,
    IN DWORD dwExtraBufferSize,
    IN OUT BYTE *pExtraBuffer
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStatUnitEnumerate(
    IN XUID xuidUnitMember,
    IN DWORD dwLeaderboardID,
    IN XONLINE_STAT_SORTORDER SortOrder,
    IN DWORD dwMaxUnitsToReturn,
    IN DWORD dwNumStatsPerUnit,
    IN const WORD *pStatsPerUnit,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStatUnitEnumerateGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINE_STAT_UNIT pUnits,
    IN DWORD dwStatCount,
    OUT XONLINE_STAT *pStats,
    OUT DWORD *pdwReturnedResults
    );

XBOXAPI
HRESULT
WINAPI
XOnlineStatReset(
    XUID xuid,
    DWORD dwLeaderBoardId,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );



//
// Arbitration
//

#define XONLINE_ARB_MAX_SUSPICIOUS_INFO_MESSAGE_LENGTH   256 // max characters, not including null termination

#define XONLINE_ARB_REGISTER_FLAG_USER_COMPETITION       0x00000001 // Arbitrated round is part of a user-organized competition
#define XONLINE_ARB_REGISTER_FLAG_PUBLISHER_COMPETITION  0x00000002 // Arbitrated round is part of a publisher-organized competition
#define XONLINE_ARB_REGISTER_FLAG_TIME_EXTENDABLE        0x00000004 // Arbitrated round duration can be extended with XOnlineArbitrationExtendRound
#define XONLINE_ARB_REGISTER_FLAG_HOST_FORWARDS_PACKETS  0x00000008 // Host will forward packets during arbitrated round
#define XONLINE_ARB_REGISTER_FLAG_TEAMS                  0x00000010 // Arbitrated round includes team participants
#define XONLINE_ARB_REGISTER_FLAG_FFA                    0x00000020 // Arbitrated round is free-for-all style of gameplay
//@@BEGIN_MSINTERNAL
#define XONLINE_ARB_VALID_REGISTER_FLAGS_MASK    (XONLINE_ARB_REGISTER_FLAG_USER_COMPETITION | \
                                                  XONLINE_ARB_REGISTER_FLAG_PUBLISHER_COMPETITION | \
                                                  XONLINE_ARB_REGISTER_FLAG_TIME_EXTENDABLE | \
                                                  XONLINE_ARB_REGISTER_FLAG_HOST_FORWARDS_PACKETS | \
                                                  XONLINE_ARB_REGISTER_FLAG_TEAMS | \
                                                  XONLINE_ARB_REGISTER_FLAG_FFA)
//@@END_MSINTERNAL

#define XONLINE_ARB_REPORT_FLAG_WAS_HOST                 0x00000001 // Caller was the host for the arbitrated round
#define XONLINE_ARB_REPORT_FLAG_VOLUNTARILY_QUITTING     0x00000002 // Caller accepts disconnect penalty and stats submitted by other participants, but wants to report connectivity or suspicious info before leaving
//@@BEGIN_MSINTERNAL
#define XONLINE_ARB_VALID_REPORT_FLAGS_MASK     (XONLINE_ARB_REPORT_FLAG_WAS_HOST | \
                                                 XONLINE_ARB_REPORT_FLAG_VOLUNTARILY_QUITTING)

#define XONLINE_ARB_DEBUG_STATUS_FLAG_IS_TOURNAMENT                     0x0001
#define XONLINE_ARB_DEBUG_STATUS_FLAG_CAN_EXTEND_TIME                   0x0002
#define XONLINE_ARB_DEBUG_STATUS_FLAG_USES_SESSION_HOST                 0x0004
#define XONLINE_ARB_DEBUG_STATUS_FLAG_FOR_TEAMS                         0x0008
#define XONLINE_ARB_DEBUG_STATUS_FLAG_FFA                               0x0010
#define XONLINE_ARB_DEBUG_STATUS_FLAG_IS_PUBLISHER_TOURNAMENT           0x0020

#define XONLINE_ARB_DEBUG_STATUS_FLAG_I_VOLUNTARILY_QUIT                0x8000
#define XONLINE_ARB_DEBUG_STATUS_FLAG_I_WAS_HOST                        0x4000
#define XONLINE_ARB_DEBUG_STATUS_FLAG_LOST_CONNECTIVITY                 0x2000
#define XONLINE_ARB_DEBUG_STATUS_FLAG_LOST_CONNECTIVITY_SUBMITTED       0x1000
#define XONLINE_ARB_DEBUG_STATUS_FLAG_TYPE_1_SUSPICIOUS_INFO_SUBMITTED  0x0800
#define XONLINE_ARB_DEBUG_STATUS_FLAG_TYPE_2_SUSPICIOUS_INFO_SUBMITTED  0x0400
#define XONLINE_ARB_DEBUG_STATUS_FLAG_TYPE_3_SUSPICIOUS_INFO_SUBMITTED  0x0200
#define XONLINE_ARB_DEBUG_STATUS_FLAG_STATS_BUNDLE_SUBMITTED            0x0100
#define XONLINE_ARB_DEBUG_STATUS_FLAG_TOURNAMENT_BUNDLE_SUBMITTED       0x0080
//@@END_MSINTERNAL


typedef struct _XONLINE_ARB_ID {
    XNKID         SessionID;            // Session ID
    ULONGLONG     qwRoundID;            // Arbitration round ID
} XONLINE_ARB_ID, *PXONLINE_ARB_ID;

typedef struct _XONLINE_ARB_REGISTRANT {
    ULONGLONG qwMachineID;                        // Machine ID for this registrant
    XUID      xuidUsers[XONLINE_MAX_LOGON_USERS]; // Array of users logged on by this registrant
    BYTE      bReliabilityValue;                  // Relative reliability value for this registrant
} XONLINE_ARB_REGISTRANT, *PXONLINE_ARB_REGISTRANT;

#pragma pack(push, 4)
typedef struct _XONLINE_ARB_SUSPICIOUS_INFO {
    CHAR   *pszMessage;              // Pointer to suspicious activity message string, up to XONLINE_ARB_MAX_SUSPICIOUS_INFO_MESSAGE_LENGTH characters
    BYTE    bNumRelatedAddresses;    // Number of addresses involved in suspicious activity
    XNADDR *pxnaddrRelatedAddresses; // Array of addresses involved in suspicious activity
    BYTE    bNumRelatedUsers;        // Number of users involved in suspicious activity
    XUID   *pxuidRelatedUsers;       // Array of users involved in suspicious activity
} XONLINE_ARB_SUSPICIOUS_INFO, *PXONLINE_ARB_SUSPICIOUS_INFO;

typedef struct _XONLINE_ARB_REPORT_DATA {
    BYTE                         bNumLostConnectivityAddresses;    // Number of addresses in lost-connectivity array
    XNADDR                      *pxnaddrLostConnectivityAddresses; // Array of addresses to whom connectivity was lost
    XONLINE_ARB_SUSPICIOUS_INFO *pSuspiciousInfoType1;             // Pointer to type 1 suspicious activity information
    XONLINE_ARB_SUSPICIOUS_INFO *pSuspiciousInfoType2;             // Pointer to type 2 suspicious activity information
    XONLINE_ARB_SUSPICIOUS_INFO *pSuspiciousInfoType3;             // Pointer to type 3 suspicious activity information
} XONLINE_ARB_REPORT_DATA, *PXONLINE_ARB_REPORT_DATA;
#pragma pack(pop)

//@@BEGIN_MSINTERNAL
#pragma pack(push, 8)
typedef struct _XONLINE_ARB_DEBUG_STATUS_USER_INFO {
    XUID    xuidUser;
    FLOAT   UserTrust;
} XONLINE_ARB_DEBUG_STATUS_USER_INFO, *PXONLINE_ARB_DEBUG_STATUS_USER_INFO;

typedef struct _XONLINE_ARB_DEBUG_STATUS_XBOX_INFO {
    BYTE                                bTimeExtendCount;
    BYTE                                bReportCount;
    WORD                                wReportFlags;                       // XONLINE_ARB_DEBUG_STATUS_FLAG_xxx
    ULONGLONG                           qwMachineID;
    INT                                 iUserCount;
    XONLINE_ARB_DEBUG_STATUS_USER_INFO  rgUserInfo[XONLINE_MAX_LOGON_USERS];
    double                              dTrust;
    BYTE                                bNormalizedTrust;
    INT                                 iBundleIndex;
    INT                                 iDisconnectedXboxCount;
    ULONGLONG                          *pqwDisconnectedMachineIDs;           // pointer only valid while task handle open
} XONLINE_ARB_DEBUG_STATUS_XBOX_INFO, *PXONLINE_ARB_DEBUG_STATUS_XBOX_INFO;

typedef struct _XONLINE_ARB_DEBUG_STATUS_BUNDLE {
    INT     iIndex;
    DWORD   dwCount;
    double  dTotalTrust;
} XONLINE_ARB_DEBUG_STATUS_BUNDLE, *PXONLINE_ARB_DEBUG_STATUS_BUNDLE;

typedef struct _XONLINE_ARB_DEBUG_STATUS_SUSPICIOUS_INFO {
    INT         iType;         // 1, 2, or 3
    char*       pszMessage;    // pointer only valid while task handle open
    INT         iXboxCount;
    ULONGLONG  *pqwMachineIDs; // pointer only valid while task handle open
    INT         iUserCount;
    ULONGLONG  *pqwUserIDs;    // pointer only valid while task handle open
} XONLINE_ARB_DEBUG_STATUS_SUSPICIOUS_INFO, *PXONLINE_ARB_DEBUG_STATUS_SUSPICIOUS_INFO;

typedef struct _XONLINE_ARB_DEBUG_STATUS {
    DWORD                                     dwTitleID;
    XONLINE_ARB_ID                            ArbID;
    double                                    dBaseTrust;
    double                                    dMinorityQuorum;
    double                                    dUserTournamentAmplification;
    double                                    dPublisherTournamentAmplification;
    DWORD                                     dwBaseSessionTime;
    double                                    dFermiK;
    WORD                                      wFlags;                            // XONLINE_ARB_DEBUG_STATUS_FLAG_xxx
    WORD                                      wMaxSessionSeconds;
    WORD                                      wSecondsLeftUntilTimeout;
    FILETIME                                  ftStartTime;
    double                                    dSessionSeconds;
    INT                                       iXboxCount;
    XONLINE_ARB_DEBUG_STATUS_XBOX_INFO       *pXboxes;                           // pointer only valid while task handle open
    INT                                       iTeamTicketCount;
    double                                    dTotalTrust;
    DWORD                                     dwReportCount;
    BOOL                                      fArbitrated;
    INT                                       iResult;
    INT                                       iNonProblematicResult;
    FLOAT                                     TrustModificationScale;
    INT                                       iBundleCount;
    XONLINE_ARB_DEBUG_STATUS_BUNDLE          *pBundles;                          // pointer only valid while task handle open
    INT                                       iSubmittedBundleIndex;
    INT                                       iSuspiciousInfoCount;
    XONLINE_ARB_DEBUG_STATUS_SUSPICIOUS_INFO *pSuspiciousInfo;                   // pointer only valid while task handle open
} XONLINE_ARB_DEBUG_STATUS, *PXONLINE_ARB_DEBUG_STATUS;
#pragma pack(pop)
//@@END_MSINTERNAL


XBOXAPI
HRESULT
WINAPI
XOnlineArbitrationCreateRoundID(
    OUT ULONGLONG *pqwRoundID
    );

XBOXAPI
HRESULT
WINAPI
XOnlineArbitrationRegister(
    IN const XONLINE_ARB_ID *pArbID,
    IN WORD wMaxRoundSeconds,
    IN DWORD dwFlags,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineArbitrationRegisterGetResults(
    IN XONLINETASK_HANDLE hTask,
    IN DWORD dwRegistrantsBufferCount,
    IN OUT XONLINE_ARB_REGISTRANT *pRegistrants,
    OUT DWORD *pdwNumRegistrants
    );

XBOXAPI
HRESULT
WINAPI
XOnlineArbitrationExtendRound(
    IN const XONLINE_ARB_ID *pArbID,
    IN WORD wMaxSecondsFromNow,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineArbitrationReport(
    IN const XONLINE_ARB_ID *pArbID,
    IN DWORD dwNumStatProcs,
    IN OPTIONAL const XONLINE_STAT_PROC *pStatProcs,
    IN OPTIONAL const XONLINE_ARB_REPORT_DATA *pReportData,
    IN DWORD dwFlags,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

//@@BEGIN_MSINTERNAL
XBOXAPI
HRESULT
WINAPI
XOnlineArbitrationDebugStatus(
    IN const XONLINE_ARB_ID *pArbID,
    IN DWORD dwMaxNumBoxes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineArbitrationDebugStatusGetResults(
    IN XONLINETASK_HANDLE hTask,
    IN OUT XONLINE_ARB_DEBUG_STATUS* pDebugStatus
    );
//@@END_MSINTERNAL

//
// Competitions
//

//
// Attribute IDs
//
#define XONLINE_QUERY_ENTITY_ID                   0x80000000
#define XONLINE_QUERY_OWNER_PUID                  0x80000001

#define XONLINE_COMP_ATTR_ID                      0x80010000
#define XONLINE_COMP_ATTR_REG_OPEN                0x80010001
#define XONLINE_COMP_ATTR_REG_CLOSE               0x80010002
#define XONLINE_COMP_ATTR_COMP_START              0x80010003
#define XONLINE_COMP_ATTR_COMP_CLEANUP            0x80010004
#define XONLINE_COMP_ATTR_COMP_CLEANUP_DAYS       0x80010004
#define XONLINE_COMP_ATTR_ROUND_FREQUENCY         0x80010005
#define XONLINE_COMP_ATTR_ROUND_INTERVAL          0x80010006
#define XONLINE_COMP_ATTR_ROUND_DAY_MASK          0x80010007
#define XONLINE_COMP_ATTR_ROUNDS                  0x80010008
#define XONLINE_COMP_ATTR_CURRENT_ROUND           0x80010009
#define XONLINE_COMP_ATTR_CURRENT_ROUND_START     0x8001000A
#define XONLINE_COMP_ATTR_CURRENT_ROUND_END       0x8001000B
#define XONLINE_COMP_ATTR_ROUND_DURATION_MIN      0x8001000B
#define XONLINE_COMP_ATTR_ROUND_ONE_START         0x8001000C
#define XONLINE_COMP_ATTR_ROUND_ONE_END           0x8001000D
#define XONLINE_COMP_ATTR_AUTOPROGRESS_DEADLINE   0x8001000F
#define XONLINE_COMP_ATTR_IS_TEAM_COMP            0x80010010
#define XONLINE_COMP_ATTR_TEAM_SIZE               0x80010011
#define XONLINE_COMP_ATTR_MAX_PUBLIC_SLOTS        0x80010012
#define XONLINE_COMP_ATTR_MAX_PRIVATE_SLOTS       0x80010013
#define XONLINE_COMP_ATTR_MIN_SLOTS               0x80010014
#define XONLINE_COMP_ATTR_BYES                    0x80010016
#define XONLINE_COMP_ATTR_BYES_GRANTED            0x80010017
#define XONLINE_COMP_ATTR_PUBLIC_ENTRANTS         0x80010018
#define XONLINE_COMP_ATTR_PRIVATE_ENTRANTS        0x80010019
#define XONLINE_COMP_ATTR_REMINDER_MIN            0x8001001A
#define XONLINE_COMP_ATTR_PLAY_BEFORE_MIN         0x8001001B
#define XONLINE_COMP_ATTR_PLAY_AFTER_MIN          0x8001001C
#define XONLINE_COMP_ATTR_STATUS                  0x8001001D
#define XONLINE_COMP_ATTR_ROUND0_LEADERBOARD_ID   0x80010020
#define XONLINE_COMP_ATTR_DEBUG_ADVANCE_TIME      0x80010023

#define XONLINE_COMP_ATTR_NAME                    0x8011000E

#define XONLINE_COMP_ATTR_RESULTS                 0x80210000


#define XONLINE_COMP_ATTR_ENTRANT_PUID            0x80020000
#define XONLINE_COMP_ATTR_ENTRANT_STATUS          0x80020001
#define XONLINE_COMP_ATTR_ENTRANT_TRUST           0x80020002
#define XONLINE_COMP_ATTR_ENTRANT_CURRENT_ROUND   0x80020003
#define XONLINE_COMP_ATTR_ENTRANT_PRIVATE_SLOT    0x80020004
#define XONLINE_COMP_ATTR_ENTRANT_SEED            0x80020005
#define XONLINE_COMP_ATTR_ENTRANT_ELIMINATED      0x80020006
#define XONLINE_COMP_ATTR_ENTRANT_CURRENT_EVENT   0x80020007
#define XONLINE_COMP_ATTR_ENTRANT_CURRENT_START   0x80020008
#define XONLINE_COMP_ATTR_ENTRANT_COMP_SORT       0x80020009
#define XONLINE_COMP_ATTR_ENTRANT_CURRENT_INDEX   0x8002000a
#define XONLINE_COMP_ATTR_ENTRANT_HRESULT         0x8002000b
#define XONLINE_COMP_ATTR_ENTRANT_SCORE           0x8002000c


#define XONLINE_COMP_ATTR_EVENT_ENTITY_ID         0x80030000
#define XONLINE_COMP_ATTR_EVENT_TOPOLOGY_ID       0x80030001
#define XONLINE_COMP_ATTR_EVENT_ROUND             0x80030002
#define XONLINE_COMP_ATTR_EVENT_START             0x80030003
#define XONLINE_COMP_ATTR_EVENT_NEXT_ENTITY       0x80030006
#define XONLINE_COMP_ATTR_EVENT_NEXT_START        0x80030007
#define XONLINE_COMP_ATTR_EVENT_P1                0x80030008
#define XONLINE_COMP_ATTR_EVENT_P1_GAMERTAG       0x81130008
#define XONLINE_COMP_ATTR_EVENT_P1_CHECKIN        0x80030009
#define XONLINE_COMP_ATTR_EVENT_P1_TRUST          0x8023000A
#define XONLINE_COMP_ATTR_EVENT_P2                0x8003000B
#define XONLINE_COMP_ATTR_EVENT_P2_GAMERTAG       0x8113000B
#define XONLINE_COMP_ATTR_EVENT_P2_CHECKIN        0x8003000C
#define XONLINE_COMP_ATTR_EVENT_P2_TRUST          0x8023000D
#define XONLINE_COMP_ATTR_EVENT_WINNER            0x8003000E
#define XONLINE_COMP_ATTR_EVENT_LOSER             0x8003000F
#define XONLINE_COMP_ATTR_EVENT_MIN               0x80030010
#define XONLINE_COMP_ATTR_EVENT_MAX               0x80030011


#define XONLINE_COMP_ATTR_BRACKET_ID              0x80040001
#define XONLINE_COMP_ATTR_BRACKET_SLOTS           0x80040002
#define XONLINE_COMP_ATTR_BRACKET_ENTRANTS        0x80040003
#define XONLINE_COMP_ATTR_BRACKET_BYES            0x80040004
#define XONLINE_COMP_ATTR_BRACKET_BYES_GRANTED    0x80040005
#define XONLINE_COMP_ATTR_BRACKET_ROUND_START     0x80040006
#define XONLINE_COMP_ATTR_BRACKET_END             0x80040008
#define XONLINE_COMP_ATTR_BRACKET_START           0x80040009
#define XONLINE_COMP_ATTR_BRACKET_STATUS          0x8004000A
#define XONLINE_COMP_ATTR_BRACKET_APD             0x8004000B
#define XONLINE_COMP_ATTR_BRACKET_LEADERBOARD     0x8004000C

#define XONLINE_COMP_ATTR_BRACKET_MIN_ROUND       0x820400F0
#define XONLINE_COMP_ATTR_BRACKET_MAX_ROUND       0x820400F1


//
// Competition status codes
//
#define XONLINE_COMP_STATUS_PRE_INIT              0
#define XONLINE_COMP_STATUS_ACTIVE                1
#define XONLINE_COMP_STATUS_COMPLETE              2
#define XONLINE_COMP_STATUS_CANCELED              0xFFFFFFFF

//
// Entrant status codes
//
#define XONLINE_COMP_STATUS_ENTRANT_REGISTERED    0
#define XONLINE_COMP_STATUS_ENTRANT_PLAYING       1
#define XONLINE_COMP_STATUS_ENTRANT_FORFEIT       2
#define XONLINE_COMP_STATUS_ENTRANT_PASS          4
#define XONLINE_COMP_STATUS_ENTRANT_FINAL         5
#define XONLINE_COMP_STATUS_ENTRANT_ELIMINATED    0xFFFFFFFF

//
// Multilevel constants
//

// Use this value for the Entity ID when calling XOnlineCompeitionSubmitResults for a multi-level competition
#define XONLINE_COMP_MULTILEVEL_ENTITY_ID         0xffffffff

//
// Multilevel bracket status Codes
//
#define XONLINE_COMP_STATUS_BRACKET_PRE_INIT      0
#define XONLINE_COMP_STATUS_BRACKET_CHECKIN       1
#define XONLINE_COMP_STATUS_BRACKET_IN_PROGRESS 2
#define XONLINE_COMP_STATUS_BRACKET_COMPLETE      3
#define XONLINE_COMP_STATUS_BRACKET_FINAL         4

//
// Multilevel entrant procs
//
#define XONLINE_COMP_ML_ENTRANTS_SEARCH_ONE      0x10001
#define XONLINE_COMP_ML_ENTRANTS_SEARCH_PUID     0x10001
#define XONLINE_COMP_ML_ENTRANTS_SEARCH_STATUS   0x10002

//
// Multilevel update procs
//
#define XONLINE_COMP_ML_ENTRANTS_UPDATE_ROUND    0x10001
#define XONLINE_COMP_ML_ENTRANTS_UPDATE_STATUS   0x10002

//
// Multilevel bracket procs
//
#define XONLINE_COMP_ML_BRACKET_SEARCH_ROUND     0x10001
#define XONLINE_COMP_ML_BRACKET_UPDATEID_SLOT_INFO 0x10001

//
// Action IDs
//
#define XONLINE_COMP_ACTION_JOIN                  1
#define XONLINE_COMP_ACTION_JOIN_PRIVATE          2
#define XONLINE_COMP_ACTION_WITHDRAW              3
#define XONLINE_COMP_ACTION_CHECKIN               4
#define XONLINE_COMP_ACTION_REQUEST_BYE           5
#define XONLINE_COMP_ACTION_REQUEST_PASS          6
#define XONLINE_COMP_ACTION_SUBMIT_RESULTS        7
#define XONLINE_COMP_ACTION_FORFEIT               8
#define XONLINE_COMP_ACTION_CANCEL                9
#define XONLINE_COMP_ACTION_EJECT                 10
#define XONLINE_COMP_ACTION_DEBUG_ADVANCE_TIME    99


//
// Limits
//
#define XONLINE_COMP_MAX_FREQUENCY              60
#define XONLINE_COMP_MIN_DURATION_MINS          5
#define XONLINE_COMP_MIN_JOB_DELAY              1
#define XONLINE_COMP_CHECKIN_WIN_SECS           5 * 60
#define XONLINE_COMP_MIN_CLEANUP_DAYS           1
#define XONLINE_COMP_MAX_CLEANUP_DAYS           365
#define XONLINE_COMP_DEFAULT_CLEANUP_DAYS       5


//
// Defined types of competition intervals
//
typedef enum
{
    XONLINE_COMP_INTERVAL_MINUTE = 2,
    XONLINE_COMP_INTERVAL_HOUR = 3,
    XONLINE_COMP_INTERVAL_DAILY = 4,
    XONLINE_COMP_INTERVAL_WEEKLY = 5

} XONLINE_COMP_INTERVAL_UNIT;

// Day mask data type
typedef DWORD XONLINE_COMP_DAY_MASK;

//
// Day Mask Constants
//
#define XONLINE_COMP_DAY_MASK_ALL             0x007F
#define XONLINE_COMP_DAY_MASK_SUNDAY          0x0001
#define XONLINE_COMP_DAY_MASK_MONDAY          0x0002
#define XONLINE_COMP_DAY_MASK_TUESDAY         0x0004
#define XONLINE_COMP_DAY_MASK_WEDNESDAY       0x0008
#define XONLINE_COMP_DAY_MASK_THURSDAY        0x0010
#define XONLINE_COMP_DAY_MASK_FRIDAY          0x0020
#define XONLINE_COMP_DAY_MASK_SATURDAY        0x0040

typedef union
{
    DWORD                   dwUnitsOfTime;
    XONLINE_COMP_DAY_MASK   DayMask;

} XONLINE_COMP_UNITS_OR_MASK;

//
// User-friendly structure for Single Eliminations
//
typedef struct
{
    DWORD       dwPrivateSlots;
    DWORD       dwPublicSlots;
    DWORD       dwMinimumPlayers;

    FILETIME    ftRegistrationOpen;
    FILETIME    ftRegistrationClose;
    FILETIME    ftCompetitionStart;
    FILETIME    ftRoundOneStart;
    FILETIME    ftRoundOneEnd;

    DWORD       dwMatchReminderAdvanceMinutes;

    XONLINE_COMP_INTERVAL_UNIT      Interval;
    XONLINE_COMP_UNITS_OR_MASK      UnitOrMask; // Mask when Interval = Day, otherwise Units of time of type Interval

    BOOL        fTeamCompetition;
    DWORD       dwTeamSize;

} XONLINE_COMP_SINGLE_ELIMINATION_ATTRIBUTES;

typedef XONLINE_COMP_SINGLE_ELIMINATION_ATTRIBUTES *PXONLINE_COMP_SINGLE_ELIMINATION_ATTRIBUTES;

//
// Structure returning results for a created competition
//
typedef struct
{
    ULONGLONG   qwCompetitionID;

} XONLINE_COMP_CREATE_RESULTS;

typedef XONLINE_COMP_CREATE_RESULTS *PXONLINE_COMP_CREATE_RESULTS;

//
// Topology results structure
//
typedef struct
{
    DWORD   dwBaseWidth;
    DWORD   dwRoundsReturned;
    DWORD   dwTotalResultEntries;
    DWORD   dwResultsSize;
    PBYTE   pbResults;
    DWORD   dwNumResultAttributeSpecs;
    PXONLINE_ATTRIBUTE_SPEC pResultAttributeSpecs;

} XONLINE_COMP_TOPOLOGY_SE_RESULTS;

typedef XONLINE_COMP_TOPOLOGY_SE_RESULTS *PXONLINE_COMP_TOPOLOGY_SE_RESULTS;

#define TOPOLOGY_ID(roundNumber, eventNumber) (((roundNumber) << 16) + (eventNumber))


XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionCreate(
    IN DWORD dwUserIndex,
    IN DWORD dwTemplate,
    IN ULONGLONG qwTeamID,
    IN DWORD dwNumCompetitionAttributes,
    IN const XONLINE_ATTRIBUTE *pCompetitionAttributes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionCreateGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINE_COMP_CREATE_RESULTS pCompResults
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionCreateSingleElimination(
    IN DWORD dwUserIndex,
    IN DWORD dwTemplate,
    IN ULONGLONG qwTeamID,
    IN const XONLINE_COMP_SINGLE_ELIMINATION_ATTRIBUTES *pDefaultAttributes,
    IN DWORD dwNumAdditionalAttributes,
    IN const XONLINE_ATTRIBUTE *pAdditionalAttributes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionSearch(
    IN DWORD dwQueryID,
    IN DWORD dwTarget,
    IN DWORD dwPage,
    IN DWORD dwResultsPerPage,
    IN DWORD dwNumSearchAttributes,
    IN const XONLINE_ATTRIBUTE *pSearchAttributes,
    IN DWORD dwNumResultAttributeSpecs,
    IN const XONLINE_ATTRIBUTE_SPEC *pResultAttributeSpecs,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionSearchGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT DWORD *pdwTotalItemsInSearchResult,
    OUT DWORD *pdwItemsReturned,
    IN OUT DWORD *pdwResultBufferSize,
    IN OUT PBYTE pbResultBuffer
    );

XBOXAPI
DWORD
WINAPI
XOnlineCompetitionGetResultsBufferSize(
    IN DWORD dwResultsPerPage,
    IN DWORD dwNumSpecs,
    IN const XONLINE_ATTRIBUTE_SPEC* pSpecs
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionManageEntrant(
    IN DWORD dwAction,
    IN DWORD dwUserIndex,
    IN DWORD dwTemplate,
    IN ULONGLONG qwTeamID,
    IN ULONGLONG qwCompetitionID,
    IN DWORD dwNumAttributes,
    IN const XONLINE_ATTRIBUTE *pAttributes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionCheckin(
    IN DWORD dwUserIndex,
    IN DWORD dwTemplate,
    IN ULONGLONG qwTeamID,
    IN ULONGLONG qwCompetitionID,
    IN ULONGLONG qwEventID,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionCancel(
    IN DWORD dwUserIndex,
    IN DWORD dwTemplate,
    IN ULONGLONG qwTeamID,
    IN ULONGLONG qwCompetitionID,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionSessionRegister(
    IN const XONLINE_ARB_ID *pArbitrationID,
    IN WORD wMaxRoundSeconds,
    IN DWORD dwArbitrationRegisterFlags,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionSessionRegisterGetResults(
    IN XONLINETASK_HANDLE hTask,
    IN DWORD dwRegistrantsBufferCount,
    OUT XONLINE_ARB_REGISTRANT *pRegistrants,
    OUT DWORD *pdwNumRegistrants
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionSubmitResults(
    IN DWORD dwTemplate,
    IN ULONGLONG qwCompetitionID,
    IN const XONLINE_ARB_ID *pArbitrationID,
    IN DWORD dwArbitrationReportFlags,
    IN const XONLINE_ARB_REPORT_DATA *pArbitrationReportData,
    IN DWORD dwNumStatProcs,
    IN const XONLINE_STAT_PROC *pStatProcs,
    IN DWORD dwNumAttributes,
    IN const XONLINE_ATTRIBUTE *pAttributes,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionTopology(
    IN DWORD dwTemplate,
    IN ULONGLONG qwCompetitionID,
    IN DWORD dwPage,
    IN DWORD dwResultsPerPage,
    IN DWORD dwStartingEventTopologyID,
    IN DWORD dwEndingEventTopologyID,
    IN DWORD dwNumResultAttributeSpecs,
    IN const XONLINE_ATTRIBUTE_SPEC *pResultAttributeSpecs,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionTopologyGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT DWORD *pdwTotalItemsInSearchResult,
    OUT DWORD *pdwItemsReturned,
    IN OUT DWORD *pdwResultBufferSize,
    IN OUT PBYTE pbResultBuffer
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionTopologySingleElimination(
    IN DWORD dwTemplate,
    IN ULONGLONG qwCompetitionID,
    IN DWORD dwOriginEventTopologyID,
    IN DWORD dwRoundsForward,
    IN DWORD dwRoundsBackward,
    IN DWORD dwTopWidth,
    IN DWORD dwNumResultAttributeSpecs,
    IN const XONLINE_ATTRIBUTE_SPEC *pResultAttributeSpecs,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineCompetitionTopologySingleEliminationGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINE_COMP_TOPOLOGY_SE_RESULTS *ppTopologyResults
    );

//
// Live Server Platform (LSP)
//

#define XONLINE_LSP_ATTR_TSADDR         0x80200001
#define XONLINE_LSP_ATTR_XNKID          0x80200002
#define XONLINE_LSP_ATTR_KEK            0x80200003

#define XONLINE_LSP_DEFAULT_DATASET_ID  0x0000AAAA


//@@BEGIN_MSINTERNAL
//@@END_CLIENTONLY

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

//@@BEGIN_CLIENTONLY

// generated from xonline/private/common/mc/sps25/imperr/imperr.pl
#define XONLINE_E_BILLING_BAN_NULL_INPUT_PARAMETER                 _HRESULT_TYPEDEF_(0x80167594) // Null input parameter passed to a Ban API
#define XONLINE_E_BILLING_ALREADY_BANNED                           _HRESULT_TYPEDEF_(0x80167599) // Already banned
#define XONLINE_E_BILLING_NOT_BANNED                               _HRESULT_TYPEDEF_(0x8016759e) // Not banned
#define XONLINE_E_BILLING_BANNEDPERSON                             _HRESULT_TYPEDEF_(0x801675bc) // This account is banned
#define XONLINE_E_BILLING_COUNTRY_CURRENCY_PI_MISMATCH             _HRESULT_TYPEDEF_(0x801675c1) // There is a country/currency/payment instrument type mismatch
#define XONLINE_E_BILLING_BANNED_PAYMENT_INSTRUMENT                _HRESULT_TYPEDEF_(0x801675c6) // The payment instrument specified is banned.
#define XONLINE_E_BILLING_INVALID_PAYMENT_INSTRUMENT_TYPE          _HRESULT_TYPEDEF_(0x801675c8) // The payment instrument type specified is invalid
#define XONLINE_E_BILLING_INVALID_CREDIT_CARD_TYPE                 _HRESULT_TYPEDEF_(0x801675cb) // The credit card type specified is invalid
#define XONLINE_E_BILLING_DECRYPTION_FAILURE                       _HRESULT_TYPEDEF_(0x801675d0) // There was a failure during decryption.  Make sure data is encrypted correctly
#define XONLINE_E_BILLING_INVALID_DD_ACCOUNT                       _HRESULT_TYPEDEF_(0x801675e4) // Direct Debit account validation failed
#define XONLINE_E_BILLING_DD_CONCATENATED_STRING_LENGTH_EXCEEDS_24 _HRESULT_TYPEDEF_(0x801675e9) // The concatenated DD account number exceeds 24.
#define XONLINE_E_BILLING_INVALID_CREDIT_CARD_NUMBER               _HRESULT_TYPEDEF_(0x80167530) // The credit card number is invalid
#define XONLINE_E_BILLING_AVS_FAILED                               _HRESULT_TYPEDEF_(0x8016760c) // Address verification failed
#define XONLINE_E_BILLING_PAYMENT_PROVIDER_CONNECTION_FAILED       _HRESULT_TYPEDEF_(0x8016761b) // Unable to connect to payment provider
#define XONLINE_E_BILLING_DD_INVALID_COUNTRY                       _HRESULT_TYPEDEF_(0x8016762f) // Invalid country code.
#define XONLINE_E_BILLING_DD_INVALID_ACCOUNT_FORMAT                _HRESULT_TYPEDEF_(0x80167634) // Invalid account format.
#define XONLINE_E_BILLING_DD_INVALID_BANKCODE_FORMAT               _HRESULT_TYPEDEF_(0x80167639) // Invalid bank code format.
#define XONLINE_E_BILLING_DD_INVALID_BRANCHCODE_FORMAT             _HRESULT_TYPEDEF_(0x8016763e) // Invalid branch code format.
#define XONLINE_E_BILLING_DD_INVALID_CHECKDIGIT_FORMAT             _HRESULT_TYPEDEF_(0x80167643) // Invalid check digit format.
#define XONLINE_E_BILLING_DD_ACCOUNT_MISSING                       _HRESULT_TYPEDEF_(0x80167648) // account missing.
#define XONLINE_E_BILLING_DD_BANKCODE_MISSING                      _HRESULT_TYPEDEF_(0x8016764d) // bank code missing.
#define XONLINE_E_BILLING_DD_BRANCHCODE_MISSING                    _HRESULT_TYPEDEF_(0x80167652) // branch code missing.
#define XONLINE_E_BILLING_DD_CHECKDIGIT_MISSING                    _HRESULT_TYPEDEF_(0x80167657) // check digit missing.
#define XONLINE_E_BILLING_DD_ERROR_IN_FIELDS                       _HRESULT_TYPEDEF_(0x8016765c) // There are fields errors.
#define XONLINE_E_BILLING_DD_INVALID_ACCOUNT_VALUE                 _HRESULT_TYPEDEF_(0x80167661) // Invalid account VALUE.
#define XONLINE_E_BILLING_DD_INVALID_BANKCODE_VALUE                _HRESULT_TYPEDEF_(0x80167666) // Invalid bank code VALUE.
#define XONLINE_E_BILLING_DD_INVALID_BRANCHCODE_VALUE              _HRESULT_TYPEDEF_(0x8016766b) // Invalid branch code VALUE.
#define XONLINE_E_BILLING_DD_INVALID_CHECKDIGIT_VALUE              _HRESULT_TYPEDEF_(0x80167670) // Invalid check digit VALUE.
#define XONLINE_E_BILLING_DD_INVALID_ACCOUNT_HOLDER_NAME           _HRESULT_TYPEDEF_(0x8016767a) // A direct debit account holder name can't be longer than 35 characters.
#define XONLINE_E_BILLING_PAYMENT_PROVIDER_CONNECTION_TIMEOUT      _HRESULT_TYPEDEF_(0x8016767f) // Payment provider connection timed out
#define XONLINE_E_BILLING_ALREADY_IN_SPECIFIED_STATE               _HRESULT_TYPEDEF_(0x80169c41) // The object is already in the desired state.
#define XONLINE_E_BILLING_REQUIRED_FIELD_MISSING                   _HRESULT_TYPEDEF_(0x80169c45) // Required field missing
#define XONLINE_E_BILLING_ACTIVE_SUBSCRIPTIONS                     _HRESULT_TYPEDEF_(0x80169c46) // The account has subscriptions on it.
#define XONLINE_E_BILLING_INVALID_ACCOUNT_SOUCE                    _HRESULT_TYPEDEF_(0x80169c4d) // Account source is not valid.
#define XONLINE_E_BILLING_INVALID_CREATION_DATE                    _HRESULT_TYPEDEF_(0x80169c4e) // Creation date cannot be later than current time.
#define XONLINE_E_BILLING_EXCEEDING_TAX_EXEMPT_LIMITS              _HRESULT_TYPEDEF_(0x80169c55) // No more tax exemptions allowed for this account.
#define XONLINE_E_BILLING_GENERATE_NEXT_ID                         _HRESULT_TYPEDEF_(0x80169c59) // Generating next id
#define XONLINE_E_BILLING_INVALID_STATE_FOR_COUNTRY                _HRESULT_TYPEDEF_(0x80169c5f) // The specified state for the country is invalid
#define XONLINE_E_BILLING_INVALID_BILLABLE_ACCOUNT_ID              _HRESULT_TYPEDEF_(0x80169cc2) // Invalid account
#define XONLINE_E_BILLING_INVALID_BILLABLE_ACCOUNT_STATUS_ID       _HRESULT_TYPEDEF_(0x80169cc7) // The account status specified is invalid
#define XONLINE_E_BILLING_INVALID_PHONE_TYPE                       _HRESULT_TYPEDEF_(0x80169cd6) // Invalid Phone Type
#define XONLINE_E_BILLING_INVALID_OFFERING_ID                      _HRESULT_TYPEDEF_(0x80169ce5) // Invalid Offering was specified
#define XONLINE_E_BILLING_INVALID_COUNTRY_CODE                     _HRESULT_TYPEDEF_(0x80169cea) // The country code specified is not valid
#define XONLINE_E_BILLING_INVALID_ADDRESS_ID                       _HRESULT_TYPEDEF_(0x80169cef) // The address id specified is not valid.
#define XONLINE_E_BILLING_INVALID_PAYMENT_METHOD_ID                _HRESULT_TYPEDEF_(0x80169cf9) // The payment instrument ID specified is invalid.
#define XONLINE_E_BILLING_SUBSCRIPTION_ALREADY_CANCELED            _HRESULT_TYPEDEF_(0x80169d08) // The subscription has already been cancelled.
#define XONLINE_E_BILLING_INVALID_SUBSCRIPTION_ID                  _HRESULT_TYPEDEF_(0x80169d0d) // The subscription id specified is invalid
#define XONLINE_E_BILLING_INVALID_PERIOD_TO_PROCESS                _HRESULT_TYPEDEF_(0x80169d2b) // An invalid period was specified.
#define XONLINE_E_BILLING_INVALID_SUBSCRIPTION_STATUS              _HRESULT_TYPEDEF_(0x80169d3a) // An invalid subscription status was specified or the state of the specified subscription does not allow this operation.
#define XONLINE_E_BILLING_VATID_DOESNOTHAVEEXPDATE                 _HRESULT_TYPEDEF_(0x80169d95) // VATIDs do not have an expiration date
#define XONLINE_E_BILLING_TAXID_EXPDATE                            _HRESULT_TYPEDEF_(0x80169d96) // Expiration date was not specified
#define XONLINE_E_BILLING_INVALID_TAX_EXEMPT_TYPE                  _HRESULT_TYPEDEF_(0x80169d97) // Invalid Tax Exempt specified
#define XONLINE_E_BILLING_NO_ACTIVE_SUBSCRIPTION                   _HRESULT_TYPEDEF_(0x80169d99) // No active subscription for adding service instance
#define XONLINE_E_BILLING_INVALID_SERVICE_INSTANCE                 _HRESULT_TYPEDEF_(0x80169d9e) // Invalid service instance for adding new user
#define XONLINE_E_BILLING_ADD_USER_TO_SERVICE_INSTANCE             _HRESULT_TYPEDEF_(0x80169da3) // Failed to add a new user to a service instance
#define XONLINE_E_BILLING_INVALID_BILLABLEACCTSTATUS               _HRESULT_TYPEDEF_(0x80169da8) // The attempted status change operation is inappropriate
#define XONLINE_E_BILLING_SERVICE_INSTANCES_NONE                   _HRESULT_TYPEDEF_(0x80169dbc) // No service instances available for specified billable account
#define XONLINE_E_BILLING_ACCOUNT_CLOSED                           _HRESULT_TYPEDEF_(0x80169dd1) // The Account is already closed
#define XONLINE_E_BILLING_BILLINGPERIOD_PAST                       _HRESULT_TYPEDEF_(0x80169dd6) // This period occurs in the past
#define XONLINE_E_BILLING_INVALID_ADJUSTMENTGUID                   _HRESULT_TYPEDEF_(0x80169dd7) // Invalid AdjustmentGUID
#define XONLINE_E_BILLING_INVALID_ADJUSMENT_FOR_PERIOD             _HRESULT_TYPEDEF_(0x80169dd8) // This Adjustment not applicable to the specified period
#define XONLINE_E_BILLING_ADJUSTMENT_TOOBIG                        _HRESULT_TYPEDEF_(0x80169dd9) // Adjustment amount is too big
#define XONLINE_E_BILLING_ADJUSTMENT_TOOSMALL                      _HRESULT_TYPEDEF_(0x80169ddb) // Adjustment amount is too small
#define XONLINE_E_BILLING_INVALID_LOCALE                           _HRESULT_TYPEDEF_(0x80169de5) // Locale string is not a valid locale
#define XONLINE_E_BILLING_INVALID_CUSTOMER_TYPE                    _HRESULT_TYPEDEF_(0x80169de6) // Customer type is not valid
#define XONLINE_E_BILLING_INVALID_CURRENCY                         _HRESULT_TYPEDEF_(0x80169de7) // Currency string is not a valid currency
#define XONLINE_E_BILLING_DATE_EXPIRED                             _HRESULT_TYPEDEF_(0x80169de8) // The date is already expired
#define XONLINE_E_BILLING_GUID_EXISTS                              _HRESULT_TYPEDEF_(0x80169de9) // The guid passed in already exists in the system
#define XONLINE_E_BILLING_INVALID_VIOLATION_ID                     _HRESULT_TYPEDEF_(0x80169dec) // The specified Violation Id is invalid
#define XONLINE_E_BILLING_MISSING_VIOLATION_ID                     _HRESULT_TYPEDEF_(0x80169ded) // The Violation Id is required
#define XONLINE_E_BILLING_NEEDTODEPROVISION                        _HRESULT_TYPEDEF_(0x80169def) // You should deprovision some serviceinstances to proceed
#define XONLINE_E_BILLING_PARTIALCONV_INITIATED                    _HRESULT_TYPEDEF_(0x80169df0) // Partial Conversion is already initiated.
#define XONLINE_E_BILLING_PARTIALCONV_EXPECTED                     _HRESULT_TYPEDEF_(0x80169df2) // The subscription is expected to be in the partial state.
#define XONLINE_E_BILLING_INVALID_CATEGORY_NAME                    _HRESULT_TYPEDEF_(0x80169df3) // Category string is not a valid catergory
#define XONLINE_E_BILLING_OFFERING_NOT_PURCHASEABLE                _HRESULT_TYPEDEF_(0x80169df5) // Offering is not purchaseable at this time
#define XONLINE_E_BILLING_OFFERING_ACCOUNT_CURRENCY_MISMATCH       _HRESULT_TYPEDEF_(0x80169df6) // The offering currency does not match the account currency
#define XONLINE_E_BILLING_OFFERING_PAYMENT_INSTRUMENT_MISMATCH     _HRESULT_TYPEDEF_(0x80169df7) // The specified offering does not support the given payment instrument type
#define XONLINE_E_BILLING_INVALID_DATE                             _HRESULT_TYPEDEF_(0x80169df8) // A date specified is not a valid date.
#define XONLINE_E_BILLING_CANNOT_EXCEED_MAX_OWNERSHIP              _HRESULT_TYPEDEF_(0x80169df9) // Cannot exceed max ownership for this offering
#define XONLINE_E_BILLING_INVALID_RESOURCE_ID                      _HRESULT_TYPEDEF_(0x80169e02) // Invalid resource ID.
#define XONLINE_E_BILLING_UNIT_OF_MEASURE_MISMATCH                 _HRESULT_TYPEDEF_(0x80169e03) // The unit of measure reported in the usage event doesn't match the one configed in billing system.
#define XONLINE_E_BILLING_INVALID_OFFERING_FOR_LOCALE              _HRESULT_TYPEDEF_(0x80169e05) // Offering doesn't exist for this Locale.
#define XONLINE_E_BILLING_NOT_A_BASE_OFFERING                      _HRESULT_TYPEDEF_(0x80169e06) // Offering is not a base offering.
#define XONLINE_E_BILLING_INVALID_ACCOUNT_STATUS                   _HRESULT_TYPEDEF_(0x80169e16) // Account state does not allow this operation.
#define XONLINE_E_BILLING_ACTIVE_SUBSCRIPTIONS_EXIST               _HRESULT_TYPEDEF_(0x80169e1b) // Active subscriptions exist on this payment instrument.
#define XONLINE_E_BILLING_PRIMARY_PHONE_REQUIRED                   _HRESULT_TYPEDEF_(0x80169e25) // Primary phone required for payment instruments.
#define XONLINE_E_BILLING_EMAIL_REQUIRED                           _HRESULT_TYPEDEF_(0x80169e2a) // An Email address on the account is required for this operation.
#define XONLINE_E_BILLING_ACCOUNT_NOT_CLOSED                       _HRESULT_TYPEDEF_(0x80169e2b) // The account should be in CLOSED state to perform this operation.
#define XONLINE_E_BILLING_INVALID_VIOLATION                        _HRESULT_TYPEDEF_(0x80169e13) // Violation is invalid.
#define XONLINE_E_BILLING_SUBSCRIPTION_IS_CANCELLED                _HRESULT_TYPEDEF_(0x80169e14) // The subscription is cancelled, and cannot change status.
#define XONLINE_E_BILLING_NO_VIOLATION                             _HRESULT_TYPEDEF_(0x80169e15) // No violation exists on this subscription.
#define XONLINE_E_BILLING_EXISTS_VIOLATION                         _HRESULT_TYPEDEF_(0x80169e17) // There are violations on this subscription.
#define XONLINE_E_BILLING_END_DATE_IN_THE_PAST                     _HRESULT_TYPEDEF_(0x80169e33) // The end date passed in is in the past.
#define XONLINE_E_BILLING_END_DATE_BEYOND_MAX                      _HRESULT_TYPEDEF_(0x80169e34) // The end date passed in is beyond the maximum allowable end date for this subscription.
#define XONLINE_E_BILLING_VIOLATION_ALREADY_SET                    _HRESULT_TYPEDEF_(0x80169e3e) // The violation is already set.
#define XONLINE_E_BILLING_NO_VIOLATION_SET                         _HRESULT_TYPEDEF_(0x80169e43) // No violation of this ID is set.
#define XONLINE_E_BILLING_INVALID_CONVERSION                       _HRESULT_TYPEDEF_(0x80169e4d) // This conversion path is not allowed.
#define XONLINE_E_BILLING_SUBS_NOT_INTERMEDIATE                    _HRESULT_TYPEDEF_(0x80169e4e) // The subscription is not in the partial state.
#define XONLINE_E_BILLING_OFFERING_NOT_PUBLISHED                   _HRESULT_TYPEDEF_(0x80169e52) // The Offering is not published.
#define XONLINE_E_BILLING_CONVERSION_NEEDTODEPROVISION             _HRESULT_TYPEDEF_(0x80169e53) // Some ServiceInstances need to be deprovisioned inorder to continue.
#define XONLINE_E_BILLING_INVALID_MANDATE_STATUS                   _HRESULT_TYPEDEF_(0x80169e57) // The mandate status specified is not valid.
#define XONLINE_E_BILLING_PI_ALREADY_GOOD                          _HRESULT_TYPEDEF_(0x80169e61) // Payment instrument status is already GOOD.
#define XONLINE_E_BILLING_PI_ALREADY_DECLINED                      _HRESULT_TYPEDEF_(0x80169e66) // Payment instrument status is already DECLINED.
#define XONLINE_E_BILLING_PI_IS_DISABLED                           _HRESULT_TYPEDEF_(0x80169e6b) // Payment instrument status is DISABLED and cannot be changed to any other status.
#define XONLINE_E_BILLING_INVALID_OFFERING_GUID                    _HRESULT_TYPEDEF_(0x80169e84) // Invalid Offering GUID.
#define XONLINE_E_BILLING_OFFERING_REQUIRES_PI                     _HRESULT_TYPEDEF_(0x80169e89) // The offering specified requires a payment instrument to be specified.
#define XONLINE_E_BILLING_DELAYED_PROVISIONING_COMPONENTS_EXIST    _HRESULT_TYPEDEF_(0x80169e93) // The offering cannot be purchased because it has delayed provisioning components.
#define XONLINE_E_BILLING_INVALID_AMOUNT_FOR_CURRENCY              _HRESULT_TYPEDEF_(0x80169e99) // Amount cannot be adjusted because it does not follow guideline of Currency (JPY or KRW).
#define XONLINE_E_BILLING_INVALID_EMAIL_ADDRESS                    _HRESULT_TYPEDEF_(0x80169ea2) // The email address specified is not a valid email address.
#define XONLINE_E_BILLING_INVALID_TAX_EXEMPT_STATUS                _HRESULT_TYPEDEF_(0x80169eac) // The tax exemption status specified is invalid.
#define XONLINE_E_BILLING_INVALID_OLD_PAYMENT_INSTRUMENT_STATUS    _HRESULT_TYPEDEF_(0x80169eb6) // The status of the old payment instrument does not allow this operation.
#define XONLINE_E_BILLING_LAST_ADMIN_ROLE                          _HRESULT_TYPEDEF_(0x8016c3c3) // It is illegal to remove the last administrator role on the account.
#define XONLINE_E_BILLING_UPDATING_MEMBERNAME                      _HRESULT_TYPEDEF_(0x8016c3c8) // Error updating membername.
#define XONLINE_E_BILLING_OBJECT_ROLE_LIMIT_EXCEEDED               _HRESULT_TYPEDEF_(0x8016c3cd) // This object has exceeded it's role limit of 100.
#define XONLINE_E_BILLING_MALFORMED_REQUEST                        _HRESULT_TYPEDEF_(0x8016ab7d) // Provision.dll: Provision request malformed
#define XONLINE_E_BILLING_WRONG_INPUT_PARAMETERS                   _HRESULT_TYPEDEF_(0x8016ab7e) // Provision.dll: Wrong input parameters
#define XONLINE_E_BILLING_MPF_CALL_FAILED                          _HRESULT_TYPEDEF_(0x8016ab7f) // Provision.dll: Microsoft Provisioning Framework call failed. %1
#define XONLINE_E_BILLING_XML_OPERATION_ERROR                      _HRESULT_TYPEDEF_(0x8016ab80) // Provision.dll: Error during XML manipulation. %1
#define XONLINE_E_BILLING_MPF_CREATE                               _HRESULT_TYPEDEF_(0x8016ab81) // Provision.dll: MPF client instantiation failed. %1
#define XONLINE_E_BILLING_CREATION                                 _HRESULT_TYPEDEF_(0x8016ab82) // Provision.dll: General error in sturtup code. %1
#define XONLINE_E_BILLING_INCREMENT_TOTAL                          _HRESULT_TYPEDEF_(0x80164e39) // Cannot update total as requested.
#define XONLINE_E_BILLING_RES_NOT_BELONG_TO_OBJECT                 _HRESULT_TYPEDEF_(0x80164e57) // The resource doesn't belong to this service instance.
#define XONLINE_E_BILLING_DECLINING_BALANCE                        _HRESULT_TYPEDEF_(0x80164e5c) // The payment instrument on the current subscription has a declining balance
#define XONLINE_E_BILLING_DUPLICATE_TRACKING_GUID                  _HRESULT_TYPEDEF_(0x80164e75) // Attempted to insert Duplicate Tracking Guid into detail_event table.
#define XONLINE_E_BILLING_INVALID_EXPIRATION_DATE                  _HRESULT_TYPEDEF_(0x80164ea7) // The credit card expiration date specified is invalid
#define XONLINE_E_BILLING_UNKNOWN_MANDATE_STATUS                   _HRESULT_TYPEDEF_(0x80164eac) // The mandate status specified is invalid
#define XONLINE_E_BILLING_INVALID_CURRENCY2                        _HRESULT_TYPEDEF_(0x80164ec0) // The input currency is incorrect.
#define XONLINE_E_BILLING_INVALID_BILLING_PERIOD                   _HRESULT_TYPEDEF_(0x80164f42) // Invalid billing period passed
#define XONLINE_E_BILLING_INVALID_ANNIV                            _HRESULT_TYPEDEF_(0x80164f9c) // Invalid billing anniversary date passed in as argument.
#define XONLINE_E_BILLING_INVALID_LINEITEM_ID                      _HRESULT_TYPEDEF_(0x80164ff6) // Invalid line item id
#define XONLINE_E_BILLING_LINE_ITEM_ID_NOT_OPEN                    _HRESULT_TYPEDEF_(0x80165046) // the specified line_item_id is not associated with a open record
#define XONLINE_E_BILLING_LINEITEM_ALREADY_OFFSET                  _HRESULT_TYPEDEF_(0x8016504b) // The line item has already been offset!
#define XONLINE_E_BILLING_INVALID_OFFSET_AMOUNT                    _HRESULT_TYPEDEF_(0x80165050) // Offset amount must be greater than 0 but no greater than original amount!
#define XONLINE_E_BILLING_CANNOT_OFFSET_HARD_SOFT_DECLINED         _HRESULT_TYPEDEF_(0x80165055) // cannot offset line item which is soft/hard declined!
#define XONLINE_E_BILLING_AMOUNT_NOT_COLLECTED_YET                 _HRESULT_TYPEDEF_(0x8016505a) // Amount has not been collected yet, cannot be offset and immediately settled.
#define XONLINE_E_BILLING_CANNOT_OFFSET_ZERO_AMOUNT                _HRESULT_TYPEDEF_(0x8016505f) // Cannot offset zero amount
#define XONLINE_E_BILLING_AMOUNT_IN_PROCESS                        _HRESULT_TYPEDEF_(0x80165064) // Amount in the process of being sent to the bank, cannot offset.
#define XONLINE_E_BILLING_INVALID_CREDIT_AMOUNT                    _HRESULT_TYPEDEF_(0x80165082) // Credit amount should not be 0.
#define XONLINE_E_BILLING_OFFSET_IMM_SETTLE_IN_PROG                _HRESULT_TYPEDEF_(0x8016509b) // It's not allowed to offset line item which is immediate_settle_in_progress state.
#define XONLINE_E_BILLING_SA_IN_STATE_UNOFFSETABLE                 _HRESULT_TYPEDEF_(0x801650a5) // The status of the settlement amount containing the line item indicates that the item can't be offset.
#define XONLINE_E_BILLING_OFFSET_AMOUNT_GREATER_THAN_ORIGINAL      _HRESULT_TYPEDEF_(0x801650aa) // The offset amount should never be greater than the original item amount.
#define XONLINE_E_BILLING_RES_BALANCE_CHANGE_ON_NONACTIVE_SUBS     _HRESULT_TYPEDEF_(0x801650af) // It's not allowed to change a resource balance for a nonactive subscription.
#define XONLINE_E_BILLING_PMN_INSERT_FAILURE                       _HRESULT_TYPEDEF_(0x801661bc) // The member name for this passport could not be added.
#define XONLINE_E_BILLING_BADSAMECARDUSEDMULTIPLETIMES             _HRESULT_TYPEDEF_(0x801661d0) // The same payment card number has been used for multiple times.
#define XONLINE_E_BILLING_PI_ALREADY_ON_ACCOUNT                    _HRESULT_TYPEDEF_(0x801661df) // The same payment instrument is already on the given account
#define XONLINE_E_BILLING_PUID_ROLE_LIMIT_EXCEEDED                 _HRESULT_TYPEDEF_(0x801661e4) // This Passport ID has exceeded it's role limit of 100.
#define XONLINE_E_BILLING_XPATHOBJECT_NOTFOUND                     _HRESULT_TYPEDEF_(0x80162710) // A select node operation failed.
#define XONLINE_E_BILLING_NOPERMISSION                             _HRESULT_TYPEDEF_(0x80162711) // Access Denied
#define XONLINE_E_BILLING_CANNOT_REMOVE_SELF                       _HRESULT_TYPEDEF_(0x80162712) // Cannot remove self from object
#define XONLINE_E_BILLING_BADXML                                   _HRESULT_TYPEDEF_(0x80162713) // The XML passed in may be malformed or may not meet the SPK requirements for this API
#define XONLINE_E_BILLING_INVALIDCOMMENTSIZE                       _HRESULT_TYPEDEF_(0x80162714) // Comment text length must be 1 to 512
#define XONLINE_E_BILLING_BADCANCELMODE                            _HRESULT_TYPEDEF_(0x80162715) // The cancel mode specified is invalid
#define XONLINE_E_BILLING_INVALID_BUF_SIZE                         _HRESULT_TYPEDEF_(0x80162716) // The input parameter has a wrong size
#define XONLINE_E_BILLING_INVALID_ROLE                             _HRESULT_TYPEDEF_(0x80162717) // The role specified is invalid
#define XONLINE_E_BILLING_INVALID_PPORT_ID                         _HRESULT_TYPEDEF_(0x80162718) // The passport id specified is invalid
#define XONLINE_E_BILLING_INVALID_ARG                              _HRESULT_TYPEDEF_(0x8016271a) // The argument specified is invalid
#define XONLINE_E_BILLING_UNKNOWN_SERVER_FAILURE                   _HRESULT_TYPEDEF_(0x8016271f) // Unknown server failure.
#define XONLINE_E_BILLING_INVALID_STATUS_VALUE                     _HRESULT_TYPEDEF_(0x80162720) // Invalid Status.  Must be ENABLED or SUSPENDED.
#define XONLINE_E_BILLING_INVALID_FILTER                           _HRESULT_TYPEDEF_(0x80162721) // The filter field is invalid.  It must be one of "Base", "Upgrade", "Downgrade", or "Renewal", or leave the filter empty.
#define XONLINE_E_BILLING_MISSING_CATEGORY                         _HRESULT_TYPEDEF_(0x80162722) // The Category field is missing.
#define XONLINE_E_BILLING_FIELD_TOO_SHORT                          _HRESULT_TYPEDEF_(0x80162723) // The input field is too short.
#define XONLINE_E_BILLING_FIELD_TOO_LONG                           _HRESULT_TYPEDEF_(0x80162724) // The input field is too long.
#define XONLINE_E_BILLING_BADZIP                                   _HRESULT_TYPEDEF_(0x80162725) // The specified zip code is incorrect
#define XONLINE_E_BILLING_ONLYONENODE                              _HRESULT_TYPEDEF_(0x80162726) // Only one of these nodes should be passed in.
#define XONLINE_E_BILLING_CSR_AUTHZ_FAILED                         _HRESULT_TYPEDEF_(0x80162728) // Only CSR callers can invoke this API.
#define XONLINE_E_BILLING_NOT_ACCOUNT_ADMIN                        _HRESULT_TYPEDEF_(0x80162729) // The caller is not an administrator of the specified account.
#define XONLINE_E_BILLING_DELEGATE_ID_UNSPECIFIED                  _HRESULT_TYPEDEF_(0x8016272a) // The delegate passport id must be specified for CSR callers.
#define XONLINE_E_BILLING_REQUESTER_ID_UNSPECIFIED                 _HRESULT_TYPEDEF_(0x8016272b) // The requester passport id must be specified.
#define XONLINE_E_BILLING_INVALID_FLAG_VALUE                       _HRESULT_TYPEDEF_(0x8016272c) // Boolean Value must be 0, 1
#define XONLINE_E_BILLING_PROVISIONING_INACTIVE_SUBSCRIPTION       _HRESULT_TYPEDEF_(0x8016272d) // Provisioning service instance for subscription status being different than active
#define XONLINE_E_BILLING_INVALID_OBJECT_ID                        _HRESULT_TYPEDEF_(0x8016272e) // The Object specified is invalid.
#define XONLINE_E_BILLING_PARTNERNOTINBILLING                      _HRESULT_TYPEDEF_(0x80162738) // The calling partner is not registered in our database.
#define XONLINE_E_BILLING_RATING_FAILURE                           _HRESULT_TYPEDEF_(0x8016273d) // A rating error has occurred, check the event log and the tracer.
#define XONLINE_S_BILLING_SVR2_STARTED                             _HRESULT_TYPEDEF_(0x80162742) // BDKSVR2 started.
#define XONLINE_S_BILLING_CSR_API_CALL_MADE                        _HRESULT_TYPEDEF_(0x80162743) // CSR call made.
#define XONLINE_E_BILLING_CSR_CALL_FROM_NONCSR                     _HRESULT_TYPEDEF_(0x80162744) // CSR call ATTEMPT BY NON CSR CALLER
#define XONLINE_E_BILLING_TRANS_BALANCE_MISMATCHING_ACCTS          _HRESULT_TYPEDEF_(0x8016274c) // from and to PI not on the same account in TransferBalance
#define XONLINE_E_BILLING_TRANS_BALANCE_TO_PI_INVALID              _HRESULT_TYPEDEF_(0x80162751) // transfer-to PI not in good status in TransferBalance
#define XONLINE_E_BILLING_TRANS_BALANCE_TO_SAME_PI                 _HRESULT_TYPEDEF_(0x80162756) // transfer-to same PI in TransferBalance
#define XONLINE_E_BILLING_TRANS_BALANCE_NOT_ALLOW                  _HRESULT_TYPEDEF_(0x8016275b) // Transferring a balance between the Payment Instrument types is not allowed
#define XONLINE_E_BILLING_INTERNAL_ERROR                           _HRESULT_TYPEDEF_(0x80162760) // Internal database inconsistencies were detected.
#define XONLINE_E_BILLING_OUTSTANDING_BALANCE                      _HRESULT_TYPEDEF_(0x80162765) // A outstanding balance exists on this payment instrument.
#define XONLINE_E_BILLING_INVALID_REFERRALDATA_XML                 _HRESULT_TYPEDEF_(0x8016276a) // Invalid ReferralData XML.  Check to make sure it exists, is between 1 and 1024 characters, and is valid xml.
#define XONLINE_E_BILLING_INVALID_GUID                             _HRESULT_TYPEDEF_(0x8016276f) // The guid specified is invalid
#define XONLINE_E_BILLING_UNSUPPORTED_PAYMENT_INSTRUMENT           _HRESULT_TYPEDEF_(0x80162774) // unsupported payment instrument type for settlebalance
#define XONLINE_E_BILLING_SUBSCRIPTION_INACTIVE                    _HRESULT_TYPEDEF_(0x80162779) // The subscription is not active.
#define XONLINE_E_BILLING_INVALID_PM_FOR_STOP_PAYMENTS             _HRESULT_TYPEDEF_(0x8016277e) // Cannot stop payments for Qwest payment method type.
#define XONLINE_E_BILLING_EXCEEDS_MAX_NUMBER_OF_USAGE_EVENTS       _HRESULT_TYPEDEF_(0x80162783) // The number of usage events reported through one ReportUsageEvent() call exceeds the maximum system can handle.
#define XONLINE_E_BILLING_FIELD_NOT_UPDATEABLE                     _HRESULT_TYPEDEF_(0x80162788) // A field specified is not updateable.
#define XONLINE_E_BILLING_DEFERRED_COMPUTE_ONLY_NOT_SUPPORTED      _HRESULT_TYPEDEF_(0x8016278d) // Calling CancelSubscription with an end date and in compute only mode is not supported.
#define XONLINE_E_BILLING_SETTLE_SHOULD_BE_THE_LAST_EVENT          _HRESULT_TYPEDEF_(0x8016278e) // The SETTLE type event should be the last one in the event list of importsettlebillingitems.
#define XONLINE_E_BILLING_PAYMENT_METHOD_NO_LONGER_VALID           _HRESULT_TYPEDEF_(0x8016278f) // The payment method used to pay for the line item is no long valid.
#define XONLINE_E_BILLING_PROCESS_USAGE_EVENTS                     _HRESULT_TYPEDEF_(0x80162790) // Failed to process some of the usage events.
#define XONLINE_E_BILLING_WRONG_OBJECT_ID_TYPE                     _HRESULT_TYPEDEF_(0x80162791) // The object ID does not contain account, subscription info.
#define XONLINE_E_BILLING_INVALID_PHONE_VALUE                      _HRESULT_TYPEDEF_(0x80162792) // The field contains invalid characters for a phone number
#define XONLINE_E_BILLING_INVALID_AMOUNT_VALUE                     _HRESULT_TYPEDEF_(0x80162797) // Amount value is invalid
#define XONLINE_E_BILLING_MISMATCH_ACCTID_IN_CLOSEBALANCE          _HRESULT_TYPEDEF_(0x80162793) // The Payment InstrumentId and the Line Item Id do not match
#define XONLINE_E_BILLING_INTERNAL_ADD_COMMENT_FAILED              _HRESULT_TYPEDEF_(0x80162794) // InternalAddComment failed. This needs to be escalated to SPG development.
#define XONLINE_E_BILLING_INVALID_IMMEDIATE_SETTLE_VALUE           _HRESULT_TYPEDEF_(0x80162795) // Only FALSE is supported for the immediate settle flag.
#define XONLINE_E_BILLING_NO_RECORDS_FOR_STOP_PAYMENTS             _HRESULT_TYPEDEF_(0x8016279c) // No eligible records were found for StopPayments API call.
#define XONLINE_E_BILLING_TAXWARE_FAILURE                          _HRESULT_TYPEDEF_(0x8016ea60) // A taxware error has occurred, check the event log and the tracer.
#define XONLINE_E_BILLING_ADDRESS_VALIDATION_FAILURE               _HRESULT_TYPEDEF_(0x8016ea61) // An error has occurred while validating address, check the event log and the tracer.
#define XONLINE_E_BILLING_ZIP_INVALID                              _HRESULT_TYPEDEF_(0x8016ea6b) // VERAZIP: ZIP Code has not been found in the database.
#define XONLINE_E_BILLING_STATE_INVALID                            _HRESULT_TYPEDEF_(0x8016ea6c) // VERAZIP: Invalid State Code passed.
#define XONLINE_E_BILLING_ZIP_CITY_MISSING                         _HRESULT_TYPEDEF_(0x8016ea6d) // VERAZIP: No Zip Code or City Name passed.
#define XONLINE_E_BILLING_STATE_ZIP_INVALID                        _HRESULT_TYPEDEF_(0x8016ea6e) // VERAZIP: State Code/ZIP Code combination passed has not been found.
#define XONLINE_E_BILLING_STATE_CITY_INVALID                       _HRESULT_TYPEDEF_(0x8016ea6f) // VERAZIP: State Code/City Name combination passed has not been found.
#define XONLINE_E_BILLING_STATE_ZIP_CITY_INVALID                   _HRESULT_TYPEDEF_(0x8016ea70) // VERAZIP: State Code/ZIP Code/City Name combination passed has not been found. Neither State Code/ZIP Code combination nor State Code/City Name combination could be found. Currently BDK doesn't return any data, this text is from VeraZip documentation.
#define XONLINE_E_BILLING_STATE_ZIP_CITY_INVALID2                  _HRESULT_TYPEDEF_(0x8016ea71) // VERAZIP: State Code, ZIP Code and City Name combination passed has not been found. Returned all ZIP codes associated with State Code/City Name combination. Currently BDK doesn't return any data, this text is from VeraZip documentation.
#define XONLINE_E_BILLING_STATE_ZIP_CITY_INVALID3                  _HRESULT_TYPEDEF_(0x8016ea72) // VERAZIP: State Code, ZIP Code and City Name combination passed has not been found. Returned all City Names and ZIP Code Extensions associated with State Code/ Zip Code combination. Currently BDK doesn't return any data, this text is from VeraZip documentation.
#define XONLINE_E_BILLING_STATE_ZIP_CITY_INVALID4                  _HRESULT_TYPEDEF_(0x8016ea73) // VERAZIP: State Code, ZIP Code and City Name combination passed has not been found. The error could be because you didn't pass in the state code.
#define XONLINE_E_BILLING_MULTIPLE_COUNTIES_FOUND                  _HRESULT_TYPEDEF_(0x8016ea7d) // VERAZIP: Two or more counties were found for State Code, ZIP Code and City Name combination. Returned all County Codes. Currently BDK doesn't return any data, this text is from VeraZip documentation.
#define XONLINE_E_BILLING_ZIP_INVALID_FOR_ENTERED_STATE            _HRESULT_TYPEDEF_(0x8016ea7e) // VERAZIP: Zip Code not valid for State Code entered.  Defaulted to State Code that matches ZIP Code entered.
#define XONLINE_E_BILLING_STATE_ZIP_COVERS_MULTIPLE_CITIES         _HRESULT_TYPEDEF_(0x8016ea89) // VERAZIP: Valid State Code and Zip Code passed, but the Zip Code covers multiple City Names. Returned all City Names for this ZIP Code. Currently BDK doesn't return any data, this text is from VeraZip documentation.
#define XONLINE_E_BILLING_MULTIPLE_CITIES_FOUND                    _HRESULT_TYPEDEF_(0x8016ea8a) // VERAZIP: Valid State Code and City Name passed, but the city has multiple ZIP Codes. Returned all ZIP Codes for this city. Currently BDK doesn't return any data, this text is from VeraZip documentation.
#define XONLINE_E_BILLING_BAD_CITYNAME_LENGTH                      _HRESULT_TYPEDEF_(0x8016ea8b) // City name length is incorrect.
#define XONLINE_E_BILLING_BAD_COUNTRYCODE_LENGTH                   _HRESULT_TYPEDEF_(0x8016ea8c) // Country code length is incorrect.
#define XONLINE_E_BILLING_BAD_STATECODE_LENGTH                     _HRESULT_TYPEDEF_(0x8016ea8d) // State/Province code length is incorrect.
#define XONLINE_E_BILLING_BAD_ZIPCODE_LENGTH                       _HRESULT_TYPEDEF_(0x8016ea8e) // Zip code length is incorrect.
#define XONLINE_E_BILLING_BAD_PRODUCTCODE_LENGTH                   _HRESULT_TYPEDEF_(0x8016ea8f) // Product code length is incorrect.
#define XONLINE_E_BILLING_BAD_BUSINESSLOCATIONCODE_LENGTH          _HRESULT_TYPEDEF_(0x8016ea90) // Business location code length is incorrect.
#define XONLINE_E_BILLING_BAD_TRANSACTIONDATE_LENGTH               _HRESULT_TYPEDEF_(0x8016ea91) // Transaction date length is incorrect.
#define XONLINE_E_BILLING_BAD_VATREGISTRATION_LENGTH               _HRESULT_TYPEDEF_(0x8016ea92) // VAT registration length is incorrect.
#define XONLINE_E_BILLING_BAD_CURRENCYCODE_LENGTH                  _HRESULT_TYPEDEF_(0x8016ea93) // Currency code length is incorrect.
#define XONLINE_E_BILLING_BAD_WTCODE_LENGTH                        _HRESULT_TYPEDEF_(0x8016ea94) // WorldTax code length is incorrect.
#define XONLINE_E_BILLING_INVALID_INPUT_TO_TAXWARE_OR_VERAZIP      _HRESULT_TYPEDEF_(0x8016ea95) // Invalid input parameter was passed to TaxWare or the VeraZip system.
#define XONLINE_E_BILLING_UNSUPPORTED_CHAR_EXIST                   _HRESULT_TYPEDEF_(0x8016ea9c) // There are unsupported characters or sequences of characters existing in the input BSTR or XML.
#define XONLINE_E_BILLING_PI_IN_DECLINE                            _HRESULT_TYPEDEF_(0x801650c8) // the payment instrument already has declines on it, transferbalance not allowed

//
// Define macors to determine special states
//
#define XONLINETASK_STATUS_AVAILABLE(hr) \
            (((hr) == XONLINETASK_S_RUNNING)?FALSE:TRUE)

#define XONLINETASK_STATUS_SUCCESSFUL_COMPLETION(hr) \
            (((hr) == XONLINETASK_S_SUCCESS)?TRUE:FALSE)

#define XONLINETASK_STATUS_FAILED(hr)           (FAILED(hr))

#define XONLINETASK_SET_COMPLETION_STATUS(hr) \
            { if (SUCCEEDED(hr)) hr = XONLINETASK_S_SUCCESS; }


// ====================================================================
// XOnline Accounts
//

// !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
// NOTE: ANY CHANGES TO THESE DEFINEs MUST ALSO
// BE MADE TO
//  //depot/xonline/private/common/mc/xon.cs
// !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
#define MAX_FIRSTNAME_SIZE       64
#define MAX_LASTNAME_SIZE        64
#define MAX_EMAIL_SIZE           129
#define MAX_PHONE_PREFIX_SIZE    12
#define MAX_PHONE_NUMBER_SIZE    12
#define MAX_PHONE_EXTENSION_SIZE 12
#define MAX_STREET_SIZE          128
#define MAX_CITY_SIZE            64
#define MAX_DISTRICT_SIZE        64
#define MAX_STATE_SIZE           64
#define MAX_COUNTRYCODE_SIZE      2
#define MAX_POSTALCODE_SIZE      16
#define MAX_CC_NAME_SIZE         64
#define MAX_CC_TYPE_SIZE         32
#define MAX_CC_NUMBER_SIZE       24
#define MAX_CC_EXPIRATION_SIZE    6
#define MAX_BANK_CODE_SIZE       64
#define MAX_BRANCH_CODE_SIZE     64
#define MAX_CHECK_DIGITS_SIZE    64
#define ACCOUNT_PIN_LENGTH        4
#define VOUCHER_LENGTH           25
#define MAX_VOUCHER_SIZE         VOUCHER_LENGTH+1



typedef struct _USER_XNAME
{
    WCHAR    wszGamerTag[XONLINE_GAMERTAG_SIZE];
}
USER_XNAME;


typedef struct _USER_ACCOUNT_INFO
{
    USER_XNAME  xname;
    BYTE        rgbPasscode[XONLINE_PASSCODE_LENGTH];
    FILETIME    ftBirthdate;
}
USER_ACCOUNT_INFO;

// priamry info required for payment
//
typedef struct _USER_PAYMENT_INFO
{
    WCHAR    wszFirstName[MAX_FIRSTNAME_SIZE];
    WCHAR    wszLastName[MAX_LASTNAME_SIZE];
    WCHAR    wszStreet1[MAX_STREET_SIZE];
    WCHAR    wszStreet2[MAX_STREET_SIZE];
    WCHAR    wszDistrict[MAX_STREET_SIZE];
    WCHAR    wszCity[MAX_CITY_SIZE];
    WCHAR    wszState[MAX_STATE_SIZE];
    BYTE     bCountryId;
    WCHAR    wszPostalCode[MAX_POSTALCODE_SIZE];
    WCHAR    wszPhonePrefix[MAX_PHONE_PREFIX_SIZE];
    WCHAR    wszPhoneNumber[MAX_PHONE_NUMBER_SIZE];
    WCHAR    wszPhoneExtension[MAX_PHONE_EXTENSION_SIZE];

    WCHAR    wszCardHolder[MAX_CC_NAME_SIZE];
    BYTE     bCardTypeId;
    WCHAR    wszCardNumber[MAX_CC_NUMBER_SIZE];
    FILETIME ftCardExpiration;

    WCHAR    wszEmail[MAX_EMAIL_SIZE];
    WCHAR    wszBankCode[MAX_BANK_CODE_SIZE];
    WCHAR    wszBranchCode[MAX_BRANCH_CODE_SIZE];
    WCHAR    wszCheckDigits[MAX_CHECK_DIGITS_SIZE];

    WCHAR    wszVoucher[MAX_VOUCHER_SIZE];

    BYTE     bMSSpam;
    BYTE     bPartnerSpam;
}
USER_PAYMENT_INFO;

// information required to restore credentials
//
typedef struct _RESTORE_ACCOUNT_INFO
{
    USER_XNAME xname;

    WCHAR      wszPostalCode[MAX_POSTALCODE_SIZE];
    WCHAR      wszPhonePrefix[MAX_PHONE_PREFIX_SIZE];
    WCHAR      wszPhoneNumber[MAX_PHONE_NUMBER_SIZE];
    WCHAR      wszPhoneExtension[MAX_PHONE_EXTENSION_SIZE];
    WCHAR      wszCardHolder[MAX_CC_NAME_SIZE];
    WCHAR      wszCardNumber[MAX_CC_NUMBER_SIZE];                   // currently the last 4 digits ONLY
}
RESTORE_ACCOUNT_INFO;

// information regarding the user account status
//
#pragma pack(push, 1)
typedef struct _USER_ACCOUNT_STATUS_INFO
{
    // Xbox Live user policy

    BOOL       bNewTermsOfService;
    BOOL       bForcedNameChangeRequired;
    FILETIME   ftSuspendedUntil;
    WORD       wTotalDaysSuspended;
    FILETIME   ftVoiceBannedUntil;
    WORD       wTotalDaysVoiceBanned;

    // Billing-related information

    HRESULT    hrBillingAccountStatus;
}
USER_ACCOUNT_STATUS_INFO;
#pragma pack(pop)

//
// information retrieved from the service about a subscription state
//

#pragma pack(push, 1)
typedef struct _SUBSCRIPTION_STATUS_INFO
{
    XOFFERING_ID  CurrentOfferId;
    BYTE          bCurrentOfferStatus;
    BYTE          bAnniversaryDate;
    FILETIME      ftStartDate;
    FILETIME      ftEndDate;
    DWORD         dwRenewalGracePeriod;
    BYTE          bRenewalStatus;
    XOFFERING_ID  RenewalOfferId;
}
SUBSCRIPTION_STATUS_INFO;
#pragma pack(pop)

typedef enum
{
    PENDING = 0,
    ENABLED,
    SUSPENDED,
    EXPIRED_WITH_VIOLATIONS,
    CANCELED,
    EXPIRED_NO_VIOLATIONS = 0x80
}
SUBSCRIPTION_OFFER_STATUS;

typedef enum
{
    NO_RENEWAL = 0,
    VOUCHER_RENEWAL,
    NORMAL_RENEWAL
}
SUBSCRIPTION_RENEWAL_STATUS;

typedef struct _SUBSCRIPTION_DETAILS
{
    BOOL                        fVoucherOffer;              // does/did the acquisition require a voucher
    XONLINE_PRICE               Price;                      // price strcture
    BOOL                        fCancelable;                // The user can cancel their account
    DWORD                       dwFreeMonthsBeforeCharge;   // free months before charge begins
    DWORD                       dwDuration;                 // duration of the recurring charge (months)
    XONLINE_OFFERING_FREQUENCY  Frequency;                  // how often charges are made
}
SUBSCRIPTION_DETAILS;

//
// Private Dashboard APIs
//

XBOXAPI
HRESULT
WINAPI
_XOnlineReserveName(
    IN LPCWSTR lpGamerTag,
    IN WORD wMaxNames,
    IN BYTE bCountryId,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );



XBOXAPI
HRESULT
WINAPI
_XOnlineGetReserveNameResults(
    IN XONLINETASK_HANDLE hTask,
    OUT USER_XNAME **ppNames,
    OUT DWORD *pdwNameCount
    );


XBOXAPI
HRESULT
WINAPI
_XOnlineValidateMTU(
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineValidateICMP(
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineCreateOwnerAccount(
    IN const USER_ACCOUNT_INFO *pUserAccount,
    IN const USER_PAYMENT_INFO *pPayInfo,
    IN HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineGetCreateOwnerAccountResults(
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINE_USER pUser
    );




XBOXAPI
HRESULT
WINAPI
_XOnlineGetCreateUserAccountResults(
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINE_USER pUser
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineGetPaymentInfo(
    IN DWORD dwUserIndex,
    IN const BYTE *prgbAccountPin,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
_XOnlineGetPaymentInfoResults(
    XONLINETASK_HANDLE hTask,
    USER_PAYMENT_INFO *pPaymentInfo
    );


XBOXAPI
HRESULT
WINAPI
_XOnlineSetPaymentInfo(
    IN DWORD dwUserIndex,
    IN const BYTE *prgbAccountPin,
    IN const USER_PAYMENT_INFO *pPayInfo,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
_XOnlineSetUserSettings(
    IN DWORD dwUserIndex,
    IN DWORD dwUserFlags,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
_XOnlineSetUserPIN(
    IN DWORD dwUserIndex,
    IN const BYTE *rgbPasscode,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
_XOnlineSetUserPINResults(
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINE_USER pUser
    );


XBOXAPI
HRESULT
WINAPI
_XOnlineVerifyBillingPIN(
    IN DWORD dwUserIndex,
    IN const BYTE *rgbAcctPIN,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineVerifyVoucher(
    IN const WCHAR *pwsVoucher,
    IN BYTE bCountryId,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineVerifyVoucherGetOffer(
    IN const WCHAR *pwsVoucher,
    IN BYTE bCountryId,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineVerifyVoucherGetOfferResults(
    IN XONLINETASK_HANDLE hTask,
    OUT XOFFERING_ID *pOfferingId
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineChangeGamerTag(
    IN DWORD dwUserIndex,
    IN const WCHAR *pwsNewGamerTag,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineRestoreAccount(
    IN const RESTORE_ACCOUNT_INFO *pAccountInfo,
    IN const BYTE *rgbPasscode,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
_XOnlineRestoreAccountResults(
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINE_USER pUser
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineChangeGamerTagResults(
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINE_USER pUser
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineTroubleshootAccount(
    IN DWORD dwUserIndex,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineTroubleshootAccountResults(
    IN XONLINETASK_HANDLE hTask,
    OUT USER_ACCOUNT_STATUS_INFO *pAccountStatus
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineSetUserAccountStatus(
    IN DWORD dwUserIndex,
    IN USER_ACCOUNT_STATUS_INFO *pStatusInfo,
    IN BOOL bResetPassword,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineClearSubscriptions(
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineAcceptTermsOfUse(
    IN DWORD dwUserIndex,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

//
// Currently private APIs used by the dashboard for renewal scenarios.
// Designed to ultimately be locked down and exposed publicly.
//

XBOXAPI
DWORD
WINAPI
_XOnlineOfferingEnumerateEligibleMaxSize(
    IN const XONLINEOFFERING_ENUM_PARAMS *pEnumParams,
    IN OPTIONAL DWORD dwTitleSpecificDataMaxSize
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineOfferingEnumerateEligible(
    IN DWORD dwUserIndex,
    IN OPTIONAL LPCWSTR pwszSubscriptionCode,
    IN const XONLINEOFFERING_ENUM_PARAMS *pEnumParams,
    OUT OPTIONAL PBYTE pbBuffer,
    IN DWORD dwBufferSize,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineOfferingEnumerateEligibleGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINEOFFERING_INFO **prgpOfferingInfo,
    OUT SUBSCRIPTION_DETAILS **prgDetails,
    OUT DWORD *pdwReturnedResults,
    OUT BOOL *pfMoreResults
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineGetSubscriptionStatus(
    IN DWORD dwUserIndex,
    IN DWORD dwServiceID,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineGetSubscriptionStatusResults(
    IN XONLINETASK_HANDLE hTask,
    OUT OPTIONAL SUBSCRIPTION_STATUS_INFO *pSubscriptionStatus,
    OUT OPTIONAL SUBSCRIPTION_DETAILS *pCurrentDetails,
    OUT OPTIONAL SUBSCRIPTION_DETAILS *pRenewalDetails
    );


XBOXAPI
HRESULT
WINAPI
_XOnlineOfferingRenewSubscription(
    IN DWORD dwUserIndex,
    IN XOFFERING_ID OfferingId,
    IN OPTIONAL const WCHAR *pwszSubscriptionCode,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );


XBOXAPI
HRESULT
WINAPI
_XOnlineOfferingDetailsInternal(
    IN DWORD dwServiceId,
    IN DWORD dwUserIndex,
    IN XOFFERING_ID OfferingId,
    IN DWORD dwLanguage,
    IN DWORD dwDescriptionIndex,
    IN OUT OPTIONAL PBYTE pbBuffer,
    IN DWORD dwBufferSize,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineOfferingDetailsNoUser(
    IN BYTE bCountryId,
    IN XOFFERING_ID OfferingId,
    IN DWORD dwLanguage,
    IN DWORD dwDescriptionIndex,
    IN OUT OPTIONAL PBYTE pbBuffer,
    IN DWORD dwBufferSize,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
_XOnlineOfferingDetailsNoUserGetResults (
    IN XONLINETASK_HANDLE hTask,
    OUT PXONLINEOFFERING_DETAILS pDetails
    );


//
// XOnline Authentication
//

#define XONLINE_KERBEROS_PRINCIPLE_NAME_SIZE   64

#define XONLINE_MAX_HD_ONLINE_USERS             8

//@@END_CLIENTONLY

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

//@@BEGIN_CLIENTONLY

#pragma pack(push, 4)

typedef struct _XC_ONLINE_USER_ACCOUNT_STRUCT
{
    XUID xuid;
    CHAR gamertag[XONLINE_GAMERTAG_SIZE];
    DWORD dwUserOptions;
    BYTE passcode[XONLINE_PASSCODE_LENGTH];
    CHAR domain[XONLINE_USERDOMAIN_SIZE];
    CHAR kerberosRealm[XONLINE_KERBEROSREALM_SIZE];
    BYTE key[XONLINE_KEY_LENGTH];
    DWORD dwSignatureTime;
    BYTE signature[XONLINE_USER_SIGNATURE_LENGTH];
} XC_ONLINE_USER_ACCOUNT_STRUCT, *PXC_ONLINE_USER_ACCOUNT_STRUCT;

typedef XC_ONLINE_USER_ACCOUNT_STRUCT XC_ONLINE_MACHINE_ACCOUNT_STRUCT, *PXC_ONLINE_MACHINE_ACCOUNT_STRUCT;

typedef struct _XC_ONLINE_USER_ACCOUNT_INDEX_STRUCT
{
    BOOL fPresent;
    BYTE abKeyIV[8];
} XC_ONLINE_USER_ACCOUNT_INDEX_STRUCT;

typedef struct _XC_ONLINE_USER_ACCOUNT_INDEX_CONFIG_STRUCT
{
    XC_ONLINE_USER_ACCOUNT_INDEX_STRUCT Users[XONLINE_MAX_HD_ONLINE_USERS];
} XC_ONLINE_USER_ACCOUNT_INDEX_CONFIG_STRUCT;

#define CONFIG_DATA_LENGTH 492
#define MACHINE_ACCOUNT_CONFIG_SECTOR   1
#define RESERVED_FOR_FUTURE_USE_CONFIG_SECTOR   2
#define USER_ACCOUNT_INDEX_CONFIG_SECTOR   3
#define BASE_USER_ACCOUNT_CONFIG_SECTOR 4

#pragma pack(pop)


// ====================================================================
// XOnline Content Delivery
//

//
// Function to kick off an enumeration of all active titles played on the
// Xbox. All titles that have been played on the Xbox and not removed will
// be enumerated. This operation, upon success, returns dwMaxResults title IDs,
// of the total number of titles on the system, whichever is less. The actual
// list of Title IDs can be retrieved using XOnlineEnumerateTitlesGetResults().
// Subsequent title IDs can be retrieved by calling
// XOnlineEnumerateTitlesContinue().
//
XBOXAPI
HRESULT
WINAPI
XOnlineEnumerateTitlesBegin(
    IN DWORD dwMaxResults,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

XBOXAPI
HRESULT
WINAPI
XOnlineEnumerateTitlesContinue(
    IN XONLINETASK_HANDLE hTask
    );

//
// Function to retrieve the results of a title enumeration.
//
XBOXAPI
HRESULT
WINAPI
XOnlineEnumerateTitlesGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT DWORD **prgTitleID,
    OUT DWORD *pdwTitleID
    );

// ====================================================================
// XRL (XOnlineDownload and XOnlineUpload) Functions
//

//
// Define extended status codes for download and upload
//
#define XONLINEDOWNLOAD_EXSTATUS_SUCCESS        (200)
#define XONLINEDOWNLOAD_EXSTATUS_TRANSERROR(es) (((es >= 400) && (es < 500))?TRUE:FALSE)
#define XONLINEDOWNLOAD_EXSTATUS_PERMERROR(es)  ((es >= 500)?TRUE:FALSE)
#define XONLINEDOWNLOAD_EXSTATUS_ANYERROR(es)   ((es >= 400)?TRUE:FALSE)

#define XONLINEUPLOAD_EXSTATUS_SUCCESS            (200)
#define XONLINEUPLOAD_EXSTATUS_NOCONTENT        (204)
#define XONLINEUPLOAD_EXSTATUS_PARTIALCONTENT   (206)
#define XONLINEUPLOAD_EXSTATUS_TRANSERROR(es)   (((es >= 400) && (es < 500))?TRUE:FALSE)
#define XONLINEUPLOAD_EXSTATUS_PERMERROR(es)    ((es >= 500)?TRUE:FALSE)
#define XONLINEUPLOAD_EXSTATUS_ANYERROR(es)     ((es >= 400)?TRUE:FALSE)

//
// Define flags for XOnlineDownloadFile
//
#define XON_DF_FORCE_DOWNLOAD            ((DWORD)0x00000001)

//
// XRL access functions
//

//
// Function to kick off downloading a resource from a service
// to memory
//
XBOXAPI
HRESULT
WINAPI
XOnlineDownloadToMemory(
    IN DWORD dwServiceID,
    IN LPCSTR lpResourcePath,
    IN OUT PBYTE pbBuffer,
    IN DWORD dwBufferSize,
    IN OPTIONAL const BYTE *pbExtraHeaders,
    IN OPTIONAL DWORD dwExtraHeadersSize,
    IN DWORD dwTimeout,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

//
// Function to kick off downloading a resoruce from a service
// to a file
//
XBOXAPI
HRESULT
WINAPI
XOnlineDownloadFile(
    IN DWORD dwServiceID,
    IN LPCSTR lpResourcePath,
    IN OUT PBYTE pbBuffer,
    IN DWORD dwBufferSize,
    IN OPTIONAL const BYTE *pbExtraHeaders,
    IN OPTIONAL DWORD dwExtraHeadersSize,
    IN DWORD dwFlags,
    IN LPCSTR lpLocalPath,
    IN DWORD dwTimeout,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

//
// Function to get the download progress
//
XBOXAPI
HRESULT
WINAPI
XOnlineDownloadGetProgress(
    IN XONLINETASK_HANDLE hTask,
    OUT OPTIONAL DWORD *pdwPercentDone,
    OUT OPTIONAL ULARGE_INTEGER *puliNumerator,
    OUT OPTIONAL ULARGE_INTEGER *puliDenominator
    );

//
// Function to return the results of a download
//
XBOXAPI
HRESULT
WINAPI
XOnlineDownloadGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT OPTIONAL LPBYTE *ppbBuffer,
    OUT OPTIONAL DWORD *pdwBufferSize,
    OUT OPTIONAL ULARGE_INTEGER *puliTotalReceived,
    OUT OPTIONAL ULARGE_INTEGER *puliContentLength,
    OUT OPTIONAL DWORD *pdwExtendedStatus,
    OUT OPTIONAL FILETIME *pftTimestamp,
    OUT OPTIONAL FILETIME *pftLastModified
    );

//
// Function to kick off uploading a memory buffer to the specified service
//
XBOXAPI
HRESULT
WINAPI
XOnlineUploadFromMemory(
    IN DWORD dwServiceID,
    IN DWORD dwThrottleType,
    IN LPCSTR lpTargetPath,
    IN OUT PBYTE pbBuffer,
    IN OUT DWORD *pdwBufferSize,
    IN OPTIONAL const BYTE *pbExtraHeaders,
    IN OPTIONAL DWORD dwExtraHeadersSize,
    IN const BYTE *pbDataToUpload,
    IN DWORD dwDataToUploadSize,
    IN DWORD dwTimeout,
    IN OPTIONAL HANDLE hWorkEvent,
    IN BOOL bPrivateAlloc,
    OUT PXONLINETASK_HANDLE phTask
    );

//
// Function to kick off uploading a local file to the specified service
//
XBOXAPI
HRESULT
WINAPI
XOnlineUploadFile(
    IN DWORD dwServiceID,
    IN LPCSTR lpTargetPath,
    IN OUT PBYTE pbBuffer,
    IN OUT DWORD *pdwBufferSize,
    IN OPTIONAL const BYTE *pbExtraHeaders,
    IN OPTIONAL DWORD dwExtraHeadersSize,
    IN LPCSTR lpLocalPath,
    IN DWORD dwTimeout,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

//
// Function to kick off uploading a local file to the specified service
//
XBOXAPI
HRESULT
WINAPI
XOnlineUploadFileByHandle(
    IN DWORD dwServiceID,
    IN LPCSTR lpTargetPath,
    IN OUT PBYTE pbBuffer,
    IN OUT DWORD *pdwBufferSize,
    IN OPTIONAL const BYTE *pbExtraHeaders,
    IN OPTIONAL DWORD dwExtraHeadersSize,
    IN HANDLE hFile,
    IN LARGE_INTEGER liFileSize,
    IN DWORD dwFlags,
    IN DWORD dwTimeout,
    IN OPTIONAL HANDLE hWorkEvent,
    OUT PXONLINETASK_HANDLE phTask
    );

//
// Function to get the upload progress
//
XBOXAPI
HRESULT
WINAPI
XOnlineUploadGetProgress(
    IN XONLINETASK_HANDLE hTask,
    OUT OPTIONAL DWORD *pdwPercentDone,
    OUT OPTIONAL ULARGE_INTEGER *puliNumerator,
    OUT OPTIONAL ULARGE_INTEGER *puliDenominator
    );

//
// Function to return the results of an upload
//
XBOXAPI
HRESULT
WINAPI
XOnlineUploadGetResults(
    IN XONLINETASK_HANDLE hTask,
    OUT OPTIONAL LPBYTE *ppbBuffer,
    OUT OPTIONAL DWORD *pdwBufferSize,
    OUT OPTIONAL ULARGE_INTEGER *puliTotalReceived,
    OUT OPTIONAL ULARGE_INTEGER *puliContentLength,
    OUT OPTIONAL DWORD *pdwExtendedStatus,
    OUT OPTIONAL FILETIME *pftTimestamp
    );
//@@END_MSINTERNAL



// ====================================================================
// Throttling Functions
//

//
// Throttle type tags
//

//@@BEGIN_MSINTERNAL
// XONLINE_PRESENCE_SERVICE
#define XONLINE_THROTTLE_TAG_XOPRESENCESUBMIT           "XOnlinePresenceSubmit"
//@@END_MSINTERNAL

// XONLINE_STATISTICS_SERVICE
#define XONLINE_THROTTLE_TAG_XOSTATLEADERENUMERATE      "XOnlineStatLeaderEnumerate"
#define XONLINE_THROTTLE_TAG_XOSTATREAD                 "XOnlineStatRead"
#define XONLINE_THROTTLE_TAG_XOSTATRESET                "XOnlineStatReset"
#define XONLINE_THROTTLE_TAG_XOSTATUNITREAD             "XOnlineStatUnitRead"
#define XONLINE_THROTTLE_TAG_XOSTATUNITENUMERATE        "XOnlineStatUnitEnumerate"
#define XONLINE_THROTTLE_TAG_XOSTATWRITE                "XOnlineStatWrite"
#define XONLINE_THROTTLE_TAG_XOSTATWRITEEX              "XOnlineStatWriteEx"

// XONLINE_QUERY_SERVICE
#define XONLINE_THROTTLE_TAG_XOQUERYSEARCH              "XOnlineQuerySearch"

// XONLINE_ARBITRATION_SERVICE
#define XONLINE_THROTTLE_TAG_XOARBITRATIONEXTENDROUND   "XOnlineArbitrationExtendRound"
#define XONLINE_THROTTLE_TAG_XOARBITRATIONREGISTER      "XOnlineArbitrationRegister"
#define XONLINE_THROTTLE_TAG_XOARBITRATIONREPORT        "XOnlineArbitrationReport"

// XONLINE_MESSAGING_SERVICE
#define XONLINE_THROTTLE_TAG_XOMESSAGESEND              "XOnlineMessageSend"

// XONLINE_TEAM_SERVICE
#define XONLINE_THROTTLE_TAG_TEAM_ENUMERATION           "Team Enumeration"


//
// Throttle flags
//
#define XONLINE_THROTTLE_FLAG_DELAY             0x00000001 // delay starting each new operation until the throttle delay period expires
#define XONLINE_THROTTLE_FLAG_FAIL              0x00000002 // return XONLINE_E_TASK_THROTTLED for new tasks that are started during the throttle delay period
#define XONLINE_THROTTLE_FLAG_CANCEL_PREVIOUS   0x00000004 // force the previous task of the same type to fail with XONLINE_E_TASK_ABORTED_BY_DUPLICATE when possible
#define XONLINE_THROTTLE_FLAG_RIP               0x00000008 // RIP in debug
#define XONLINE_THROTTLE_FLAG_IGNORE_SERVER     0x00000010 // ignore any changes in the delay or flags that the server requests, debug only

#define XONLINE_VALID_THROTTLE_FLAGS            (XONLINE_THROTTLE_FLAG_DELAY | \
                                                 XONLINE_THROTTLE_FLAG_FAIL | \
                                                 XONLINE_THROTTLE_FLAG_CANCEL_PREVIOUS | \
                                                 XONLINE_THROTTLE_FLAG_RIP | \
                                                 XONLINE_THROTTLE_FLAG_IGNORE_SERVER)

XBOXAPI
HRESULT
WINAPI
XOnlineThrottleSet(
    IN DWORD dwServiceID,
    IN LPCSTR szThrottleTag,
    IN DWORD dwThrottleFlags,
    IN DWORD dwDelay
    );



XBOXAPI
HRESULT
WINAPI
XOnlineThrottleGet(
    IN DWORD dwServiceID,
    IN LPCSTR szThrottleTag,
    OUT DWORD *pdwThrottleFlags,
    OUT DWORD *pdwDelay
    );



//@@BEGIN_MSINTERNAL
//@@END_CLIENTONLY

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

//@@BEGIN_CLIENTONLY
// ---------------------------------------------------------------------------------------
// XOnline Api List
// ---------------------------------------------------------------------------------------

#define XONLINEAPILIST() \
    XONAPI_(HRESULT,                XOnlineStartup, (const XONLINE_STARTUP_PARAMS *pxosp), (pxosp)) \
    XONAPI_(HRESULT,                XOnlineCleanup, (), ()) \
    XONAPI (HRESULT,                XOnlineTaskContinue, (XONLINETASK_HANDLE hTask), (hTask)) \
    XONAPI (HRESULT,                XOnlineTaskClose, (XONLINETASK_HANDLE hTask), (hTask)) \
    XONAPI (HRESULT,                XOnlineGetUsers, (PXONLINE_USER pUsers, DWORD *pdwUsers), (pUsers, pdwUsers)) \
    XONAPI (HRESULT,                XOnlineLogon, (const XONLINE_USER *pUsers, const DWORD *pdwServiceIDs, DWORD dwServices, HANDLE hWorkEvent, PXONLINETASK_HANDLE pHandle), (pUsers, pdwServiceIDs, dwServices, hWorkEvent, pHandle)) \
    XONAPI (HRESULT,                XOnlineLogonTaskGetResults, (XONLINETASK_HANDLE hLogonTask), (hLogonTask)) \
    XONAPI (HRESULT,                XOnlineChangeLogonUsers, (const XONLINE_USER *pUsers, HANDLE hWorkEvent, PXONLINETASK_HANDLE pHandle), (pUsers, hWorkEvent, pHandle)) \
    XONAPI (HRESULT,                XOnlineChangeLogonUsersTaskGetResults, (XONLINETASK_HANDLE hTask, HRESULT *phr), (hTask, phr)) \
    XONAPI (PXONLINE_USER,          XOnlineGetLogonUsers, (), ()) \
    XONAPI (HRESULT,                XOnlineGetServiceInfo, (DWORD dwServiceID, PXONLINE_SERVICE_INFO pServiceInfo), (dwServiceID, pServiceInfo)) \
    XONAPI (HRESULT,                XOnlineSilentLogon, (const DWORD *pdwServiceIDs, DWORD dwServices, HANDLE hWorkEvent, PXONLINETASK_HANDLE pHandle), (pdwServiceIDs, dwServices, hWorkEvent, pHandle)) \
    XONAPI (HRESULT,                XOnlineSaveLogonState, (PXONLINE_LOGON_STATE pLogonState), (pLogonState)) \
    XONAPI (HRESULT,                XOnlineRetrieveLogonState, (const XONLINE_LOGON_STATE *pLogonState, PXONLINE_USER pUsers, DWORD *pdwServiceIDs, DWORD *pdwServices), (pLogonState, pUsers, pdwServiceIDs, pdwServices)) \
    XONAPI (HRESULT,                XOnlineDashUpdate, (const LAUNCH_DATA *pld), (pld)) \
    XONAPI (HRESULT,                XOnlineTitleUpdate, (DWORD dwContext), (dwContext)) \
    XONAPI (HRESULT,                XOnlineTitleUpdateEx, (const LD_UPDATE *pldUpdate), (pldUpdate)) \
    XONAPI (HRESULT,                XOnlineOfferingPurchase, (DWORD dwUserIndex, XOFFERING_ID OfferingId, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, OfferingId, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineOfferingCancel, (DWORD dwUserIndex, XOFFERING_ID OfferingId, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, OfferingId, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineOfferingDetails, (DWORD dwUserIndex, XOFFERING_ID OfferingId, DWORD dwLanguage, DWORD dwDescriptionIndex, PBYTE pbBuffer, DWORD dwBufferSize, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, OfferingId, dwLanguage, dwDescriptionIndex, pbBuffer, dwBufferSize, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineOfferingDetailsGetResults, (XONLINETASK_HANDLE hTask, PXONLINEOFFERING_DETAILS pDetails), (hTask, pDetails)) \
    XONAPI (DWORD,                  XOnlineOfferingDetailsMaxSize, (DWORD dwTitleSpecificDataMaxSize), (dwTitleSpecificDataMaxSize)) \
    XONAPI (HRESULT,                XOnlineOfferingPriceFormat, (XONLINE_PRICE *pPrice, LPWSTR lpFormattedPrice, DWORD *pdwLength, DWORD dwExtendedCharsFilter), (pPrice, lpFormattedPrice, pdwLength, dwExtendedCharsFilter)) \
    XONAPI (HRESULT,                XOnlineOfferingVerifyLicense, (XOFFERING_ID OfferingId, DWORD dwUserAccounts, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (OfferingId, dwUserAccounts, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineOfferingIsNewContentAvailable, (DWORD dwBitFilter, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwBitFilter, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineOfferingEnumerate, (DWORD dwUserIndex, const XONLINEOFFERING_ENUM_PARAMS *pEnumParams, PBYTE pbBuffer, DWORD dwBufferSize, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, pEnumParams, pbBuffer, dwBufferSize, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineOfferingEnumerateGetResults, (XONLINETASK_HANDLE hTask, PXONLINEOFFERING_INFO **prgpOfferingInfo, DWORD *pdwReturnedResults, BOOL *pfMoreResults), (hTask, prgpOfferingInfo, pdwReturnedResults, pfMoreResults)) \
    XONAPI (DWORD,                  XOnlineOfferingEnumerateMaxSize, (const XONLINEOFFERING_ENUM_PARAMS *pEnumParams, DWORD dwTitleSpecificDataMaxSize), (pEnumParams, dwTitleSpecificDataMaxSize)) \
    XONAPI (HRESULT,                XOnlineContentInstall, (XOFFERING_ID OfferingId, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (OfferingId, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineContentInstallFromDVD, (const CHAR* lpResourcePath, DWORD dwTitleId, XOFFERING_ID OfferingId, DWORD dwBitFlags, const BYTE *pbSymmetricKey, DWORD dwSymmetricKeySize, const BYTE *pbPublicKey, DWORD dwPublicKeySize, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (lpResourcePath, dwTitleId, OfferingId, dwBitFlags, pbSymmetricKey, dwSymmetricKeySize, pbPublicKey, dwPublicKeySize, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineContentInstallGetProgress, (XONLINETASK_HANDLE hTask, DWORD *pdwPercentDone, ULONGLONG *pqwNumerator, ULONGLONG *pqwDenominator), (hTask, pdwPercentDone, pqwNumerator, pqwDenominator)) \
    XONAPI (HRESULT,                XOnlineContentInstallGetSize, (XONLINETASK_HANDLE hTask, DWORD *pdwTotalInstalledSizeInBlocks, DWORD *pdwAdditionalBlocksRequired), (hTask, pdwTotalInstalledSizeInBlocks, pdwAdditionalBlocksRequired)) \
    XONAPI (HRESULT,                XOnlineContentSetSecurityKey, (const BYTE *pbSecretKey), (pbSecretKey)) \
    XONAPI (HRESULT,                XOnlineMatchSessionCreate, (DWORD dwPublicCurrent, DWORD dwPublicAvailable, DWORD dwPrivateCurrent, DWORD dwPrivateAvailable, DWORD dwNumAttributes, PXONLINE_ATTRIBUTE pAttributes, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwPublicCurrent, dwPublicAvailable, dwPrivateCurrent, dwPrivateAvailable, dwNumAttributes, pAttributes, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineMatchSessionUpdate, (XNKID SessionID, DWORD dwPublicCurrent, DWORD dwPublicAvailable, DWORD dwPrivateCurrent, DWORD dwPrivateAvailable, DWORD dwNumAttributes, PXONLINE_ATTRIBUTE pAttributes, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (SessionID, dwPublicCurrent, dwPublicAvailable, dwPrivateCurrent, dwPrivateAvailable, dwNumAttributes, pAttributes, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineMatchSessionGetInfo, (XONLINETASK_HANDLE hTask, XNKID *pSessionID, XNKEY *pKeyExchangeKey), (hTask, pSessionID, pKeyExchangeKey)) \
    XONAPI (HRESULT,                XOnlineMatchSessionDelete, (XNKID SessionID, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (SessionID, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineMatchSessionFindFromID, (XNKID SessionID, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (SessionID, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineMatchSearch, (DWORD dwProcedureIndex, DWORD dwNumResults, DWORD dwNumAttributes, const XONLINE_ATTRIBUTE *pAttributes, DWORD dwResultsLen, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwProcedureIndex, dwNumResults, dwNumAttributes, pAttributes, dwResultsLen, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineMatchSearchGetResults, (XONLINETASK_HANDLE hTask, PXONLINE_MATCH_SEARCHRESULT **prgpSearchResults, DWORD *pdwReturnedResults), (hTask, prgpSearchResults, pdwReturnedResults)) \
    XONAPI (HRESULT,                XOnlineMatchSearchParse, (const XONLINE_MATCH_SEARCHRESULT *pSearchResult, DWORD dwNumSessionAttributes, const XONLINE_ATTRIBUTE_SPEC *pSessionAttributeSpec, PVOID pQuerySession), (pSearchResult, dwNumSessionAttributes, pSessionAttributeSpec, pQuerySession)) \
    XONAPI (DWORD,                  XOnlineMatchSearchResultsLen, (DWORD dwNumResults, DWORD dwNumSessionAttributes, const XONLINE_ATTRIBUTE_SPEC *pSessionAttributeSpec), (dwNumResults, dwNumSessionAttributes, pSessionAttributeSpec)) \
    XONAPI (HRESULT,                XOnlineTitleNameStartup, (HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineTitleNameLookup, (DWORD dwTitleId, DWORD dwLanguage, DWORD dwMaxTitleNameChars, LPWSTR lpTitleName), (dwTitleId, dwLanguage, dwMaxTitleNameChars, lpTitleName)) \
    XONAPI (HRESULT,                XOnlineTitleNameSetName, (DWORD dwTitleId, DWORD dwLanguage, LPCWSTR lpTitleName), (dwTitleId, dwLanguage, lpTitleName)) \
    XONAPI (HRESULT,                XOnlineTitleNameReset, (), ()) \
    XONAPI (BOOL,                   XOnlineTitleIdIsSameTitle, (DWORD dwTitleID), (dwTitleID)) \
    XONAPI (BOOL,                   XOnlineTitleIdIsSamePublisher, (DWORD dwTitleID), (dwTitleID)) \
    XONAPI (HRESULT,                XOnlineNotificationSetState, (DWORD dwUserIndex, DWORD dwStateFlags, XNKID sessionID, DWORD dwStateData, const BYTE *pbStateData), (dwUserIndex, dwStateFlags, sessionID, dwStateData, pbStateData)) \
    XONAPI (BOOL,                   XOnlineGetNotification, (DWORD dwUserIndex, XONLINE_NOTIFICATION_TYPE NotificationType), (dwUserIndex, NotificationType)) \
    XONAPI (BOOL,                   XOnlineGetNotificationEx, (DWORD dwUserIndex, PXONLINE_NOTIFICATION_EX_INFO pNotificationInfo, DWORD *pdwStateFlags), (dwUserIndex, pNotificationInfo, pdwStateFlags))\
    XONAPI (HRESULT,                XOnlineGetSession, (XNADDR *pxnaddr, XNKID *pxnkid, XNKEY *pxnkey), (pxnaddr, pxnkid, pxnkey)) \
    XONAPI (HRESULT,                XOnlineGetUserSession, (DWORD dwUserIndex, XUID xuidPeer, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask, PXONLINE_PEER_SESSION_RESULTS pResults), (dwUserIndex, xuidPeer, hWorkEvent, phTask, pResults)) \
    XONAPI (HRESULT,                XOnlineFriendsStartup, (HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineFriendsEnumerate, (DWORD dwUserIndex, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineFriendsEnumerateFinish, (XONLINETASK_HANDLE hTask), (hTask)) \
    XONAPI (DWORD,                  XOnlineFriendsGetLatest, (DWORD dwUserIndex, DWORD dwFriendBufferCount, PXONLINE_FRIEND pFriendBuffer), (dwUserIndex, dwFriendBufferCount, pFriendBuffer)) \
    XONAPI (HRESULT,                XOnlineFriendsGetLatestByRange, (DWORD dwUserIndex, DWORD dwRangeStart, DWORD *pdwFriendBuffer, PXONLINE_FRIEND pFriendBuffer, DWORD *pdwFriendsBefore, DWORD *pdwFriendsAfter), (dwUserIndex, dwRangeStart, pdwFriendBuffer, pFriendBuffer, pdwFriendsBefore, pdwFriendsAfter)) \
    XONAPI (HRESULT,                XOnlineFriendsGetLatestByFocus, (DWORD dwUserIndex, XUID xuidFriendFocus, DWORD dwBeforeFocus, DWORD *pdwFriendBuffer, PXONLINE_FRIEND pFriendBuffer, DWORD *pdwFriendsBefore, DWORD *pdwFriendsAfter), (dwUserIndex, xuidFriendFocus, dwBeforeFocus, pdwFriendBuffer, pFriendBuffer, pdwFriendsBefore, pdwFriendsAfter)) \
    XONAPI (HRESULT,                XOnlineFriendsGetTitleName, (DWORD dwTitleId, DWORD dwLanguage, DWORD dwMaxTitleNameChars, LPWSTR lpTitleName), (dwTitleId, dwLanguage, dwMaxTitleNameChars, lpTitleName)) \
    XONAPI (HRESULT,                XOnlineFriendsRemove, (DWORD dwUserIndex, const XONLINE_FRIEND *pFriend), (dwUserIndex, pFriend)) \
    XONAPI (HRESULT,                XOnlineFriendsRequest, (DWORD dwUserIndex, XUID xuidToUser), (dwUserIndex, xuidToUser)) \
    XONAPI (HRESULT,                XOnlineFriendsRequestByName, (DWORD dwUserIndex, LPCSTR lpUserName, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, lpUserName, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineFriendsGameInvite, (DWORD dwUserIndex, XNKID SessionID, DWORD dwFriendListCount, const XONLINE_FRIEND *pToFriendList), (dwUserIndex, SessionID, dwFriendListCount, pToFriendList)) \
    XONAPI (HRESULT,                XOnlineFriendsRevokeGameInvite, (DWORD dwUserIndex, XNKID SessionID, DWORD dwFriendListCount, const XONLINE_FRIEND *pToFriendList), (dwUserIndex, SessionID, dwFriendListCount, pToFriendList)) \
    XONAPI (HRESULT,                XOnlineFriendsAnswerRequest, (DWORD dwUserIndex, const XONLINE_FRIEND *pToFriend, XONLINE_REQUEST_ANSWER_TYPE Answer), (dwUserIndex, pToFriend, Answer)) \
    XONAPI (HRESULT,                XOnlineFriendsAnswerGameInvite, (DWORD dwUserIndex, const XONLINE_FRIEND *pToFriend, XONLINE_GAMEINVITE_ANSWER_TYPE Answer), (dwUserIndex, pToFriend, Answer)) \
    XONAPI (HRESULT,                XOnlineFriendsJoinGame, (DWORD dwUserIndex, const XONLINE_FRIEND *pToFriend), (dwUserIndex, pToFriend)) \
    XONAPI (HRESULT,                XOnlineFriendsGetAcceptedGameInvite, (PXONLINE_ACCEPTED_GAMEINVITE pAcceptedGameInvite), (pAcceptedGameInvite)) \
    XONAPI (HRESULT,                XOnlineMutelistGet, (DWORD dwUserIndex, DWORD dwMutelistUserBufferCount, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask, PXONLINE_MUTELISTUSER pMutelistUserBuffer, DWORD *pdwNumMutelistUsers), (dwUserIndex, dwMutelistUserBufferCount, hWorkEvent, phTask, pMutelistUserBuffer, pdwNumMutelistUsers)) \
    XONAPI (HRESULT,                XOnlineMutelistStartup, (HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineMutelistAdd, (DWORD dwUserIndex, XUID xUserID), (dwUserIndex, xUserID)) \
    XONAPI (HRESULT,                XOnlineMutelistRemove, (DWORD dwUserIndex, XUID xUserID), (dwUserIndex, xUserID)) \
    XONAPI (HRESULT,                XOnlineFeedbackSend, (DWORD dwUserIndex, XUID xTargetUser, XONLINE_FEEDBACK_TYPE FeedbackType, const XONLINE_FEEDBACK_PARAMS *pParams, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, xTargetUser, FeedbackType, pParams, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineEnumerateTitlesBegin, (DWORD dwMaxResults, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwMaxResults, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineEnumerateTitlesContinue, (XONLINETASK_HANDLE hTask), (hTask)) \
    XONAPI (HRESULT,                XOnlineEnumerateTitlesGetResults, (XONLINETASK_HANDLE hTask, DWORD **prgTitleID, DWORD *pdwTitleID), (hTask, prgTitleID, pdwTitleID)) \
    XONAPI (HRESULT,                XOnlineDownloadToMemory, (DWORD dwServiceID, LPCSTR lpResourcePath, PBYTE pbBuffer, DWORD dwBufferSize, const BYTE *pbExtraHeaders, DWORD dwExtraHeadersSize, DWORD dwTimeout, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwServiceID, lpResourcePath, pbBuffer, dwBufferSize, pbExtraHeaders, dwExtraHeadersSize, dwTimeout, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineDownloadFile, (DWORD dwServiceID, LPCSTR lpResourcePath, PBYTE pbBuffer, DWORD dwBufferSize, const BYTE *pbExtraHeaders, DWORD dwExtraHeadersSize, DWORD dwFlags, LPCSTR lpLocalPath, DWORD dwTimeout, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwServiceID, lpResourcePath, pbBuffer, dwBufferSize, pbExtraHeaders, dwExtraHeadersSize, dwFlags, lpLocalPath, dwTimeout, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineDownloadGetProgress, (XONLINETASK_HANDLE hTask, DWORD *pdwPercentDone, ULARGE_INTEGER *puliNumerator, ULARGE_INTEGER *puliDenominator), (hTask, pdwPercentDone, puliNumerator, puliDenominator)) \
    XONAPI (HRESULT,                XOnlineDownloadGetResults, (XONLINETASK_HANDLE hTask, LPBYTE *ppbBuffer, DWORD *pdwBufferSize, ULARGE_INTEGER *puliTotalReceived, ULARGE_INTEGER *puliContentLength, DWORD *pdwExtendedStatus, FILETIME *pftTimestamp, FILETIME *pftLastModified), (hTask, ppbBuffer, pdwBufferSize, puliTotalReceived, puliContentLength, pdwExtendedStatus, pftTimestamp, pftLastModified)) \
    XONAPI (HRESULT,                XOnlineUploadFromMemory, (DWORD dwServiceID, DWORD dwThrottleType, LPCSTR lpTargetPath, PBYTE pbBuffer, DWORD *pdwBufferSize, const BYTE *pbExtraHeaders, DWORD dwExtraHeadersSize, const BYTE *pbDataToUpload, DWORD dwDataToUploadSize, DWORD dwTimeout, HANDLE hWorkEvent, BOOL bPrivateAlloc, PXONLINETASK_HANDLE phTask), (dwServiceID, dwThrottleType, lpTargetPath, pbBuffer, pdwBufferSize, pbExtraHeaders, dwExtraHeadersSize, pbDataToUpload, dwDataToUploadSize, dwTimeout, hWorkEvent, bPrivateAlloc, phTask)) \
    XONAPI (HRESULT,                XOnlineUploadFile, (DWORD dwServiceID, LPCSTR lpTargetPath, PBYTE pbBuffer, DWORD *pdwBufferSize, const BYTE *pbExtraHeaders, DWORD dwExtraHeadersSize, LPCSTR lpLocalPath, DWORD dwTimeout, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwServiceID, lpTargetPath, pbBuffer, pdwBufferSize, pbExtraHeaders, dwExtraHeadersSize, lpLocalPath, dwTimeout, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineUploadFileByHandle, (DWORD dwServiceID, LPCSTR lpTargetPath, PBYTE pbBuffer, DWORD *pdwBufferSize, const BYTE *pbExtraHeaders, DWORD dwExtraHeadersSize, HANDLE hFile, LARGE_INTEGER liFileSize, DWORD dwFlags, DWORD dwTimeout, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwServiceID, lpTargetPath, pbBuffer, pdwBufferSize, pbExtraHeaders, dwExtraHeadersSize, hFile, liFileSize, dwFlags, dwTimeout, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineUploadGetProgress, (XONLINETASK_HANDLE hTask, DWORD *pdwPercentDone, ULARGE_INTEGER *puliNumerator, ULARGE_INTEGER *puliDenominator), (hTask, pdwPercentDone, puliNumerator, puliDenominator)) \
    XONAPI (HRESULT,                XOnlineUploadGetResults, (XONLINETASK_HANDLE hTask, LPBYTE *ppbBuffer, DWORD *pdwBufferSize, ULARGE_INTEGER *puliTotalReceived, ULARGE_INTEGER *puliContentLength, DWORD *pdwExtendedStatus, FILETIME *pftTimestamp), (hTask, ppbBuffer, pdwBufferSize, puliTotalReceived, puliContentLength, pdwExtendedStatus, pftTimestamp)) \
    XONAPI (HRESULT,                XOnlineVerifyNickname, (LPCWSTR lpNickname, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (lpNickname, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineStatWrite, (DWORD dwNumStatSpecs, const XONLINE_STAT_SPEC *pStatSpecs, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwNumStatSpecs, pStatSpecs, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineStatRead, (DWORD dwNumStatSpecs, const XONLINE_STAT_SPEC *pStatSpecs, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwNumStatSpecs, pStatSpecs,  hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineStatReadGetResult, (XONLINETASK_HANDLE hTask, DWORD dwNumStatSpecs, PXONLINE_STAT_SPEC pStatSpecs, DWORD dwExtraBufferSize, BYTE *pExtraBuffer), (hTask, dwNumStatSpecs, pStatSpecs, dwExtraBufferSize, pExtraBuffer)) \
    XONAPI (HRESULT,                XOnlineStatLeaderEnumerate, (const XUID *pxuidPagePivot, DWORD dwPageStart, DWORD dwPageSize, DWORD dwLeaderboardID, DWORD dwNumStatsPerUser, const WORD *pStatsPerUser, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (pxuidPagePivot, dwPageStart, dwPageSize, dwLeaderboardID, dwNumStatsPerUser, pStatsPerUser, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineStatLeaderEnumerateGetResults, (XONLINETASK_HANDLE hTask, DWORD dwUserCount, PXONLINE_STAT_USER pUsers, DWORD dwStatCount, PXONLINE_STAT pStats, DWORD *pdwLeaderboardSize, DWORD *pdwReturnedResults, DWORD dwExtraBufferSize, BYTE *pExtraBuffer), (hTask, dwUserCount, pUsers, dwStatCount, pStats, pdwLeaderboardSize, pdwReturnedResults, dwExtraBufferSize, pExtraBuffer)) \
    XONAPI (HRESULT,                XOnlineStatReset, (XUID xuid, DWORD dwLeaderBoardId, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (xuid, dwLeaderBoardId, hWorkEvent, phTask)) \
    XONAPI (DWORD,                  _XOnlineLogonTaskGetStatus, (XONLINETASK_HANDLE hLogonTask, DWORD *pdwStatusEx), (hLogonTask, pdwStatusEx)) \
    XONAPI (PBYTE,                  _XOnlineGetLogonUserPrivateFlags, (), ()) \
    XONAPI (BOOL,                   _XOnlineDontUseTicketCacheOnNextLogon, (), ()) \
    XONAPI (HRESULT,                _XOnlineGetMachineID, (ULONGLONG *pqwMachineID), (pqwMachineID)) \
    XONAPI (HRESULT,                _XOnlineGetSerialNumber, (CHAR abSerialNumber[12]), (abSerialNumber)) \
    XONAPI (HRESULT,                _XOnlineGetUsersFromHD, (PXONLINE_USER pUsers, DWORD *pdwUsers), (pUsers, pdwUsers)) \
    XONAPI (HRESULT,                _XOnlineGetUserFromMU, (DWORD dwPort, DWORD dwSlot, PXONLINE_USER pUser), (dwPort, dwSlot, pUser)) \
    XONAPI (HRESULT,                _XOnlineAddUserToHD, (PXONLINE_USER pUser), (pUser)) \
    XONAPI (HRESULT,                _XOnlineSetUserInMU, (CHAR chDrive, PXONLINE_USER pUser), (chDrive, pUser)) \
    XONAPI (HRESULT,                _XOnlineRemoveUserFromHD, (PXONLINE_USER pUser), (pUser)) \
    XONAPI (BOOL,                   _XOnlineIsUserCredentialPresent, (PXONLINE_USER pUser), (pUser)) \
    XONAPI (BOOL,                   _XOnlineIsLoggedOn, (), ()) \
    XONAPI (HRESULT,                _XOnlineOverrideInfo, (LPSTR lpXOnlineIniFile), (lpXOnlineIniFile)) \
    XONAPI (BOOL,                   _XOnlineCleanupAsyncIO, (), ()) \
    XONAPI (DWORD,                  _XOnlineGetTitleId, (), ()) \
    XONAPI (DWORD,                  _XOnlineGetTitleVersion, (), ()) \
    XONAPI (DWORD,                  _XOnlineSetTitleId, (DWORD dwTitleId), (dwTitleId)) \
    XONAPI (DWORD,                  _XOnlineSetTitleVersion, (DWORD dwTitleVersion), (dwTitleVersion)) \
    XONAPI (DWORD,                  _XOnlineSetTitleGameRegion, (DWORD dwTitleGameRegion), (dwTitleGameRegion)) \
    XONAPI (BOOL,                   _XOnlineSetFakeMachineIdHMAC, (DWORD dwSize, const CHAR *pchNewFakeMachineIdHMAC), (dwSize, pchNewFakeMachineIdHMAC)) \
    XONAPI (HRESULT,                _XOnlineReserveName, (LPCWSTR lpGamerTag, WORD wMaxNames, BYTE bCountryId, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (lpGamerTag, wMaxNames, bCountryId, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineGetReserveNameResults, (XONLINETASK_HANDLE hTask, USER_XNAME **ppNames, DWORD *pdwNameCount), (hTask, ppNames, pdwNameCount)) \
    XONAPI (HRESULT,                _XOnlineCreateOwnerAccount, (const USER_ACCOUNT_INFO *pAccountInfo, const USER_PAYMENT_INFO *pPayInfo, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (pAccountInfo, pPayInfo, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineGetCreateOwnerAccountResults, (XONLINETASK_HANDLE hTask, PXONLINE_USER pUser), (hTask, pUser)) \
    XONAPI (HRESULT,                _XOnlineOfferingPurchaseInternal, (DWORD dwServiceId, DWORD dwThrottleType, DWORD dwUserIndex, XOFFERING_ID OfferingId, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwServiceId, dwThrottleType, dwUserIndex, OfferingId, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineOfferingEnumerateInternal, (DWORD dwServiceId, DWORD dwThrottleType, DWORD dwUserIndex, const XONLINEOFFERING_ENUM_PARAMS *pEnumParams, PBYTE pbBuffer, DWORD dwBufferSize, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwServiceId, dwThrottleType, dwUserIndex, pEnumParams, pbBuffer, dwBufferSize, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineOfferingDetailsInternal, (DWORD dwServiceId, DWORD dwUserIndex, XOFFERING_ID OfferingId, DWORD dwLanguage, DWORD dwDescriptionIndex, PBYTE pbBuffer, DWORD dwBufferSize, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwServiceId, dwUserIndex, OfferingId, dwLanguage, dwDescriptionIndex, pbBuffer, dwBufferSize, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineOfferingDetailsNoUser, (BYTE bCountryId, XOFFERING_ID OfferingId, DWORD dwLanguage, DWORD dwDescriptionIndex, PBYTE pbBuffer, DWORD dwBufferSize, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (bCountryId, OfferingId, dwLanguage, dwDescriptionIndex, pbBuffer, dwBufferSize, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineOfferingDetailsNoUserGetResults, (XONLINETASK_HANDLE hTask, PXONLINEOFFERING_DETAILS pDetails), (hTask, pDetails)) \
    XONAPI (HRESULT,                _XOnlineGetPaymentInfo, (DWORD dwUserIndex, const BYTE *prgbAccountPin, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, prgbAccountPin, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineGetPaymentInfoResults, (XONLINETASK_HANDLE hTask, USER_PAYMENT_INFO *pPaymentInfo), (hTask, pPaymentInfo)) \
    XONAPI (HRESULT,                _XOnlineSetPaymentInfo, (DWORD dwUserIndex, const BYTE *prgbAccountPin, const USER_PAYMENT_INFO *pPayInfo, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, prgbAccountPin, pPayInfo, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineSetUserSettings, (DWORD dwUserIndex, DWORD dwUserFlags, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, dwUserFlags, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineSetUserPIN, (DWORD dwUserIndex, const BYTE *rgbPasscode, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, rgbPasscode, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineSetUserPINResults, (XONLINETASK_HANDLE hTask, PXONLINE_USER pUser), (hTask, pUser)) \
    XONAPI (HRESULT,                _XOnlineVerifyBillingPIN, (DWORD dwUserIndex, const BYTE *rgbAcctPIN, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, rgbAcctPIN, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineVerifyVoucher, (const WCHAR *pwsVoucher, BYTE bCountryId, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (pwsVoucher, bCountryId, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineVerifyVoucherGetOffer, (const WCHAR *pwsVoucher, BYTE bCountryId, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (pwsVoucher, bCountryId, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineVerifyVoucherGetOfferResults, (XONLINETASK_HANDLE hTask, XOFFERING_ID *pOfferingId), (hTask, pOfferingId)) \
    XONAPI (HRESULT,                _XOnlineRestoreAccount, (const RESTORE_ACCOUNT_INFO *pAccountInfo, const BYTE *rgbPasscode, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (pAccountInfo, rgbPasscode, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineRestoreAccountResults, (XONLINETASK_HANDLE hTask, PXONLINE_USER pUser), (hTask, pUser)) \
    XONAPI (HRESULT,                _XOnlineChangeGamerTag, (DWORD dwUserIndex, const WCHAR *pwsGamerTag, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, pwsGamerTag, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineChangeGamerTagResults, (XONLINETASK_HANDLE hTask, PXONLINE_USER pUser), (hTask, pUser)) \
    XONAPI (HRESULT,                _XOnlineSetUserAccountStatus, (DWORD dwUserIndex, USER_ACCOUNT_STATUS_INFO *pStatusInfo, BOOL bResetPassword, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, pStatusInfo, bResetPassword, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineClearSubscriptions, (HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineAcceptTermsOfUse, (DWORD dwUserIndex, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineTroubleshootAccount, (DWORD dwUserIndex, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineTroubleshootAccountResults, (XONLINETASK_HANDLE hTask, USER_ACCOUNT_STATUS_INFO *pAccountStatus), (hTask, pAccountStatus)) \
    XONAPI (HRESULT,                _XOnlinePostalCodeLookup, (BYTE bCountryCode, LPCWSTR wszPostalCode, DWORD dwMaxResults, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (bCountryCode, wszPostalCode, dwMaxResults, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlinePostalCodeLookupGetResults, (XONLINETASK_HANDLE hTask, DWORD *pdwResults, PXONLINE_POSTAL_LOOKUP_RESULT *ppResults), (hTask, pdwResults, ppResults))\
    XONAPI (DWORD,                  _XOnlineOfferingEnumerateEligibleMaxSize, (const XONLINEOFFERING_ENUM_PARAMS *pEnumParams, DWORD dwTitleSpecificDataMaxSize), (pEnumParams, dwTitleSpecificDataMaxSize)) \
    XONAPI (HRESULT,                _XOnlineOfferingEnumerateEligible, (DWORD dwUserIndex, LPCWSTR pwszSubscriptionCode, const XONLINEOFFERING_ENUM_PARAMS *pEnumParams, PBYTE pbBuffer, DWORD dwBufferSize, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, pwszSubscriptionCode, pEnumParams, pbBuffer, dwBufferSize, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineOfferingEnumerateEligibleGetResults, (XONLINETASK_HANDLE hTask, PXONLINEOFFERING_INFO **prgpOfferingInfo, SUBSCRIPTION_DETAILS **prgDetails, DWORD *pdwReturnedResults, BOOL *pfMoreResults), (hTask, prgpOfferingInfo, prgDetails, pdwReturnedResults, pfMoreResults)) \
    XONAPI (HRESULT,                _XOnlineGetSubscriptionStatus, (DWORD dwUserIndex, DWORD dwServiceID, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, dwServiceID, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineGetSubscriptionStatusResults, (XONLINETASK_HANDLE hTask, SUBSCRIPTION_STATUS_INFO *pSubscriptionStatus, SUBSCRIPTION_DETAILS *pCurrentDetails, SUBSCRIPTION_DETAILS *pRenewalDetails), (hTask, pSubscriptionStatus, pCurrentDetails, pRenewalDetails)) \
    XONAPI (HRESULT,                _XOnlineOfferingRenewSubscription, (DWORD dwUserIndex, XOFFERING_ID OfferingId, const WCHAR *pwszSubscriptionCode, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, OfferingId, pwszSubscriptionCode, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineReadAcceptedGameInvite, (PXONLINE_ACCEPTED_GAMEINVITE pAcceptedGameInvite), (pAcceptedGameInvite)) \
    XONAPI (HRESULT,                _XOnlineClearServiceTicketCache, (), ()) \
    XONAPI (HRESULT,                _XOnlineValidateMTU, (HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (hWorkEvent, phTask)) \
    XONAPI (HRESULT,                _XOnlineValidateICMP, (HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (hWorkEvent, phTask)) \

#define XONLIVESIGNAPILIST() \
    XONAPI (HRESULT,                XOnlineSignatureVerify, (const XONLINE_SIGNATURE_TO_VERIFY *rgSignaturesToVerify, DWORD dwSignaturesToVerify, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (rgSignaturesToVerify, dwSignaturesToVerify, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineSignatureVerifyGetResults, (XONLINETASK_HANDLE hTask, HRESULT **prgHresults, DWORD *pdwHresults), (hTask, prgHresults, pdwHresults))\

#define XONSTOREAPILIST() \
    XONAPI (HRESULT,                XOnlineStatWriteGetResult, (XONLINETASK_HANDLE hTask, HANDLE *phServerFileReference, PXONLINE_STAT_ATTACHMENT_REFERENCE *prgReferences, DWORD *pdwReferences), (hTask, phServerFileReference, prgReferences, pdwReferences)) \
    XONAPI (HRESULT,                XOnlineStorageUpload, (HANDLE hServerFileReference, LPCSTR szDirectory, DWORD dwUploadFlags, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (hServerFileReference, szDirectory, dwUploadFlags, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineStorageCreateServerPath, (DWORD dwFacility, ULONGLONG qwUserID, ULONGLONG qwTeamID, LPCWSTR wszStorageFileName, LPWSTR wszStorageServerPath, DWORD *pcchStorageServerPath), (dwFacility, qwUserID, qwTeamID, wszStorageFileName, wszStorageServerPath, pcchStorageServerPath))\
    XONAPI (HRESULT,                XOnlineStorageUploadByServerPath, (DWORD dwFacility, DWORD dwUserIndex, LPCWSTR wszStorageFileName, FILETIME ftServerExpirationDate, LPCSTR szDirectory, DWORD dwUploadFlags, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwFacility, dwUserIndex, wszStorageFileName, ftServerExpirationDate, szDirectory, dwUploadFlags, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineStorageDownload, (DWORD dwFacility, DWORD dwUserIndex, LPCWSTR wszStoragePath, LPCSTR szInstallDirectory, DWORD dwDownloadFlags, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwFacility, dwUserIndex, wszStoragePath, szInstallDirectory, dwDownloadFlags, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineStorageUploadFromMemory, (DWORD dwFacility, DWORD dwUserIndex, LPCWSTR wszStorageFileName, FILETIME ftServerExpirationDate, PBYTE pbDataToUpload, DWORD cbDataToUpload, DWORD dwUploadFlags, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwFacility, dwUserIndex, wszStorageFileName, ftServerExpirationDate, pbDataToUpload, cbDataToUpload, dwUploadFlags, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineStorageDownloadToMemory, (DWORD dwFacility, DWORD dwUserIndex, LPCWSTR wszStoragePath, PBYTE pbReceiveBuffer, DWORD cbReceiveBuffer, DWORD dwDownloadFlags, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwFacility, dwUserIndex, wszStoragePath, pbReceiveBuffer, cbReceiveBuffer, dwDownloadFlags, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineStorageDownloadToMemoryGetResults, (XONLINETASK_HANDLE hTask, PBYTE *ppbReceivedData, DWORD *pcbReceivedData, DWORD *pcbDataTotal, ULONGLONG *pqwOwnerPuid, FILETIME *pftCreationDate), (hTask, ppbReceivedData, pcbReceivedData, pcbDataTotal, pqwOwnerPuid, pftCreationDate))\
    XONAPI (HRESULT,                XOnlineStorageDeleteFile, (DWORD dwFacility, DWORD dwUserIndex, LPCWSTR wszStorageFileName, HANDLE hWorkEvent, XONLINETASK_HANDLE *phTask), (dwFacility, dwUserIndex, wszStorageFileName, hWorkEvent, phTask))\
    XONAPI (HRESULT ,               XOnlineStorageEnumerate, (DWORD dwFacility, DWORD dwUserIndex, LPCWSTR wszStorageEnumerationPath, DWORD dwStartingIndex, DWORD cMaxResultsToReturn, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwFacility, dwUserIndex, wszStorageEnumerationPath, dwStartingIndex, cMaxResultsToReturn, hWorkEvent, phTask))\
    XONAPI (HRESULT ,               XOnlineStorageEnumerateGetResults, (XONLINETASK_HANDLE hTask, DWORD *pdwTotalResults, DWORD *pdwResultsReturned, PXONLINESTORAGE_FILE_INFO **prgpStorageFileInfo), (hTask, pdwTotalResults, pdwResultsReturned, prgpStorageFileInfo))\
    XONAPI (HRESULT,                XOnlineStorageGetProgress, (XONLINETASK_HANDLE hTask, DWORD *pdwPercentDone, ULONGLONG *pqwNumerator, ULONGLONG *pqwDenominator), (hTask, pdwPercentDone, pqwNumerator, pqwDenominator))\
    XONAPI (HRESULT,                XOnlineStorageGetInstallLocation, (DWORD dwFacility, LPCWSTR wszStoragePath, LPSTR szLocation, DWORD *pdwLocationSize), (dwFacility, wszStoragePath, szLocation, pdwLocationSize)) \

#define XONGAMEDATAAPILIST() \
    XONAPI (HRESULT,                XOnlineGameDataUpload, (LPCSTR szRelativeURL, DWORD dwFlags, DWORD dwTimeout, const BYTE *pbUsageData, DWORD dwUsageDataSize, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (szRelativeURL, dwFlags, dwTimeout, pbUsageData, dwUsageDataSize, hWorkEvent, phTask))\

#define XONMESSAGINGAPILIST() \
    XONAPI (HRESULT,                XOnlineMessageEnumerate, (DWORD dwUserIndex, XONLINE_MSG_SUMMARY *pMsgSummaries, DWORD *pdwNumMsgSummaries), (dwUserIndex, pMsgSummaries, pdwNumMsgSummaries)) \
    XONAPI (HRESULT,                XOnlineMessageSummary, (DWORD dwUserIndex, DWORD dwMessageID, XONLINE_MSG_SUMMARY *pMsgSummary), (dwUserIndex, dwMessageID, pMsgSummary)) \
    XONAPI (HRESULT,                XOnlineMessageDetails, (DWORD dwUserIndex, DWORD dwMessageID, DWORD dwMessageFlagsToSet, DWORD dwMessageFlagsToClear, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, dwMessageID, dwMessageFlagsToSet, dwMessageFlagsToClear, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineMessageDetailsGetResultsSummary, (XONLINETASK_HANDLE hTask, XONLINE_MSG_SUMMARY *pMsgSummary, DWORD *pdwNumProperties, ULONGLONG *pqwAttachmentsSize), (hTask, pMsgSummary, pdwNumProperties, pqwAttachmentsSize)) \
    XONAPI (HRESULT,                XOnlineMessageDetailsGetResultsProperty, (XONLINETASK_HANDLE hTask, WORD wPropTag, DWORD dwPropValueBufferSize, PVOID pPropValue, DWORD *pdwPropValueSize, DWORD *pdwAttachmentFlags), (hTask, wPropTag, dwPropValueBufferSize, pPropValue, pdwPropValueSize, pdwAttachmentFlags)) \
    XONAPI (HRESULT,                XOnlineMessageDownloadAttachmentToMemory, (XONLINETASK_HANDLE hDetailsTask, WORD wPropTag, PBYTE pbBuffer, DWORD dwBufferSize, HANDLE hWorkEvent, PXONLINETASK_HANDLE phDownloadTask), (hDetailsTask, wPropTag, pbBuffer, dwBufferSize, hWorkEvent, phDownloadTask)) \
    XONAPI (HRESULT,                XOnlineMessageDownloadAttachmentToMemoryGetResults, (XONLINETASK_HANDLE hDownloadTask, PBYTE *ppbReceivedData, DWORD *pdwReceivedDataSize, DWORD *pdwTotalDataSize), (hDownloadTask, ppbReceivedData, pdwReceivedDataSize, pdwTotalDataSize)) \
    XONAPI (HRESULT,                XOnlineMessageDownloadAttachmentToDirectory, (XONLINETASK_HANDLE hDetailsTask, WORD wPropTag, LPCSTR lpLocalPath, HANDLE hWorkEvent, PXONLINETASK_HANDLE phDownloadTask), (hDetailsTask, wPropTag, lpLocalPath, hWorkEvent, phDownloadTask)) \
    XONAPI (HRESULT,                XOnlineMessageDownloadAttachmentGetProgress, (XONLINETASK_HANDLE hDownloadTask, DWORD *pdwPercentDone, ULONGLONG *pqwNumerator, ULONGLONG *pqwDenominator), (hDownloadTask, pdwPercentDone, pqwNumerator, pqwDenominator)) \
    XONAPI (HRESULT,                XOnlineMessageSetFlags, (DWORD dwUserIndex, DWORD dwMessageID, DWORD dwMessageFlagsToSet, DWORD dwMessageFlagsToClear, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, dwMessageID, dwMessageFlagsToSet, dwMessageFlagsToClear, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineMessageDelete, (DWORD dwUserIndex, DWORD dwMessageID, BOOL fBlockSender), (dwUserIndex, dwMessageID, fBlockSender)) \
    XONAPI (HRESULT,                XOnlineMessageCreate, (BYTE bMsgType, WORD wNumProperties, WORD wExpectedValuesSize, ULONGLONG qwMessageContext, DWORD dwMessageFlags, WORD wExpireMinutes, XONLINE_MSG_HANDLE *phMsg), (bMsgType, wNumProperties, wExpectedValuesSize, qwMessageContext, dwMessageFlags, wExpireMinutes, phMsg)) \
    XONAPI (HRESULT,                XOnlineMessageDestroy, (XONLINE_MSG_HANDLE hMsg), (hMsg)) \
    XONAPI (HRESULT,                XOnlineMessageSetProperty, (XONLINE_MSG_HANDLE hMsg, WORD wPropTag, DWORD dwPropValueSize, const VOID *pPropValue, DWORD dwAttachmentFlags), (hMsg, wPropTag, dwPropValueSize, pPropValue, dwAttachmentFlags)) \
    XONAPI (HRESULT,                XOnlineMessageSend, (DWORD dwUserIndexSender, XONLINE_MSG_HANDLE hMsg, DWORD dwRecipientCount, const XUID *pxuidRecipients, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndexSender, hMsg, dwRecipientCount, pxuidRecipients, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineMessageSendGetProgress, (XONLINETASK_HANDLE hTask, DWORD *pdwPercentDone, ULONGLONG *pqwNumerator, ULONGLONG *pqwDenominator), (hTask, pdwPercentDone, pqwNumerator, pqwDenominator)) \
    XONAPI (HRESULT,                XOnlineMessageSendGetResults, (XONLINETASK_HANDLE hTask, XONLINE_MSG_SEND_RESULT *pMsgSendResults), (hTask, pMsgSendResults)) \
    XONAPI (HRESULT,                XOnlineMessageRevoke, (DWORD dwUserIndex, DWORD dwNumMsgSendResults, const XONLINE_MSG_SEND_RESULT *pMsgSendResults, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, dwNumMsgSendResults, pMsgSendResults, hWorkEvent, phTask)) \
    XONAPI (BOOL,                   XOnlineMessageSetSummaryRefresh, (BOOL fEnable), (fEnable)) \
    XONAPI (HRESULT,                XOnlineMessageEnableReceivingFamilyTitleIDs, (DWORD dwNumTitleIDs, const DWORD *pdwTitleIDs), (dwNumTitleIDs, pdwTitleIDs)) \
    XONAPI (HRESULT,                XOnlineMessageSetSendingFamilyTitleID, (DWORD dwTitleID), (dwTitleID)) \
    XONAPI (HRESULT,                _XOnlineMessageGetProperty, (XONLINE_MSG_HANDLE hMsg, WORD wPropTag, DWORD dwPropValueBufferSize, PVOID pPropValue, DWORD *pdwPropValueSize, DWORD *pdwAttachmentFlags), (hMsg, wPropTag, dwPropValueBufferSize, pPropValue, pdwPropValueSize, pdwAttachmentFlags)) \

#define XONSTATSV3APILIST() \
    XONAPI (HRESULT,                XOnlineStatWriteEx, (DWORD dwNumStatProcs, const XONLINE_STAT_PROC *pStatProcs, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwNumStatProcs, pStatProcs, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineStatUnitRead, (const XUID *pxuidUnitMembers, DWORD dwNumStatSpecUnits, const XONLINE_STAT_SPEC_UNIT *pStatSpecUnits, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (pxuidUnitMembers, dwNumStatSpecUnits, pStatSpecUnits,    hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineStatUnitReadGetResult, (XONLINETASK_HANDLE hTask, DWORD dwNumStatSpecUnits, XONLINE_STAT_SPEC_UNIT *pStatSpecUnits), (hTask, dwNumStatSpecUnits, pStatSpecUnits)) \
    XONAPI (HRESULT,                XOnlineStatUnitEnumerate, (XUID xuidUnitMember, DWORD dwLeaderboardID, XONLINE_STAT_SORTORDER SortOrder, DWORD dwMaxUnitsToReturn, DWORD dwNumStatsPerUnit, const WORD *pStatsPerUnit, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (xuidUnitMember, dwLeaderboardID, SortOrder, dwMaxUnitsToReturn, dwNumStatsPerUnit, pStatsPerUnit, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineStatUnitEnumerateGetResults, (XONLINETASK_HANDLE hTask, XONLINE_STAT_UNIT *pUnits, DWORD dwStatCount, XONLINE_STAT *pStats, DWORD *pdwReturnedResults), (hTask, pUnits, dwStatCount, pStats, pdwReturnedResults)) \

#define XONARBITRATIONAPILIST() \
    XONAPI (HRESULT,                XOnlineArbitrationCreateRoundID, (ULONGLONG *pqwRoundID), (pqwRoundID)) \
    XONAPI (HRESULT,                XOnlineArbitrationRegister, (const XONLINE_ARB_ID *pArbID, WORD wMaxRoundSeconds, DWORD dwFlags, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (pArbID, wMaxRoundSeconds, dwFlags, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineArbitrationRegisterGetResults, (XONLINETASK_HANDLE hTask, DWORD dwRegistrantsBufferCount, XONLINE_ARB_REGISTRANT *pRegistrants, DWORD *pdwNumRegistrants), (hTask, dwRegistrantsBufferCount, pRegistrants, pdwNumRegistrants)) \
    XONAPI (HRESULT,                XOnlineArbitrationExtendRound, (const XONLINE_ARB_ID *pArbID, WORD wMaxSecondsFromNow, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (pArbID, wMaxSecondsFromNow, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineArbitrationReport, (const XONLINE_ARB_ID *pArbID, DWORD dwNumStatProcs, const XONLINE_STAT_PROC *pStatProcs, const XONLINE_ARB_REPORT_DATA *pReportData, DWORD dwFlags, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (pArbID, dwNumStatProcs, pStatProcs, pReportData, dwFlags, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineArbitrationDebugStatus, (const XONLINE_ARB_ID *pArbID, DWORD dwMaxNumBoxes, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (pArbID, dwMaxNumBoxes, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineArbitrationDebugStatusGetResults, (XONLINETASK_HANDLE hTask, XONLINE_ARB_DEBUG_STATUS* pDebugStatus), (hTask, pDebugStatus)) \

#define XONCOMPETITIONAPILIST() \
    XONAPI (HRESULT,                XOnlineCompetitionCreate, (DWORD dwUserIndex, DWORD dwTemplate, ULONGLONG qwTeamID, DWORD dwNumCompetitionAttributes, const XONLINE_ATTRIBUTE *pCompetitionAttributes, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, dwTemplate, qwTeamID, dwNumCompetitionAttributes, pCompetitionAttributes, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineCompetitionCreateGetResults, (XONLINETASK_HANDLE hTask, PXONLINE_COMP_CREATE_RESULTS pCompResults), (hTask, pCompResults))\
    XONAPI (HRESULT,                XOnlineCompetitionCreateSingleElimination, (DWORD dwUserIndex, DWORD dwTemplate, ULONGLONG qwTeamID, const XONLINE_COMP_SINGLE_ELIMINATION_ATTRIBUTES *pDefaultAttributes, DWORD dwNumAdditionalAttributes, const XONLINE_ATTRIBUTE *pAdditionalAttributes, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, dwTemplate, qwTeamID, pDefaultAttributes, dwNumAdditionalAttributes, pAdditionalAttributes, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineCompetitionSearch, (DWORD dwQueryID, DWORD dwTarget, DWORD dwPage, DWORD dwResultsPerPage, DWORD dwNumSearchAttributes, const XONLINE_ATTRIBUTE *pSearchAttributes, DWORD dwNumResultAttributeSpecs, const XONLINE_ATTRIBUTE_SPEC *pResultAttributeSpecs, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwQueryID, dwTarget, dwPage, dwResultsPerPage, dwNumSearchAttributes, pSearchAttributes, dwNumResultAttributeSpecs, pResultAttributeSpecs, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineCompetitionSearchGetResults, (XONLINETASK_HANDLE hTask, DWORD *pdwTotalItemsInSearchResult, DWORD *pdwItemsReturned, DWORD *pdwResultBufferSize, PBYTE pbResultBuffer), (hTask, pdwTotalItemsInSearchResult, pdwItemsReturned, pdwResultBufferSize, pbResultBuffer))\
    XONAPI (DWORD  ,                XOnlineCompetitionGetResultsBufferSize, (DWORD dwResultsPerPage, DWORD dwNumSpecs, const XONLINE_ATTRIBUTE_SPEC* pSpecs), (dwResultsPerPage, dwNumSpecs, pSpecs)) \
    XONAPI (HRESULT,                XOnlineCompetitionManageEntrant, (DWORD dwAction, DWORD dwUserIndex, DWORD dwTemplate, ULONGLONG qwTeamID, ULONGLONG qwCompetitionID, DWORD dwNumAttributes, const XONLINE_ATTRIBUTE *pAttributes, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwAction, dwUserIndex, dwTemplate, qwTeamID, qwCompetitionID, dwNumAttributes, pAttributes, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineCompetitionCheckin, (DWORD dwUserIndex, DWORD dwTemplate, ULONGLONG qwTeamID, ULONGLONG qwCompetitionID, ULONGLONG qwEventID, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, dwTemplate, qwTeamID, qwCompetitionID, qwEventID, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineCompetitionCancel, (DWORD dwUserIndex, DWORD dwTemplate, ULONGLONG qwTeamID, ULONGLONG qwCompetitionID, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, dwTemplate, qwTeamID, qwCompetitionID, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineCompetitionSessionRegister, (const XONLINE_ARB_ID *pArbitrationID, WORD wMaxRoundSeconds, DWORD dwArbitrationRegisterFlags, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (pArbitrationID, wMaxRoundSeconds, dwArbitrationRegisterFlags, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineCompetitionSessionRegisterGetResults, (XONLINETASK_HANDLE hTask, DWORD dwRegistrantsBufferCount, XONLINE_ARB_REGISTRANT *pRegistrants, DWORD *pdwNumRegistrants), (hTask, dwRegistrantsBufferCount, pRegistrants, pdwNumRegistrants))\
    XONAPI (HRESULT,                XOnlineCompetitionSubmitResults, (DWORD dwTemplate, ULONGLONG qwCompetitionID, const XONLINE_ARB_ID *pArbitrationID, DWORD dwArbitrationReportFlags, const XONLINE_ARB_REPORT_DATA *pArbitrationReportData, DWORD dwNumStatProcs, const XONLINE_STAT_PROC *pStatProcs, DWORD dwNumAttributes, const XONLINE_ATTRIBUTE *pAttributes, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwTemplate, qwCompetitionID, pArbitrationID, dwArbitrationReportFlags, pArbitrationReportData, dwNumStatProcs, pStatProcs, dwNumAttributes, pAttributes, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineCompetitionTopology, (DWORD dwTemplate, ULONGLONG qwCompetitionID, DWORD dwPage, DWORD dwResultsPerPage, DWORD dwStartingEventTopologyID, DWORD dwEndingEventTopologyID, DWORD dwNumResultAttributeSpecs, const XONLINE_ATTRIBUTE_SPEC *pResultAttributeSpecs, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwTemplate, qwCompetitionID, dwPage, dwResultsPerPage, dwStartingEventTopologyID, dwEndingEventTopologyID, dwNumResultAttributeSpecs, pResultAttributeSpecs, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineCompetitionTopologyGetResults, (XONLINETASK_HANDLE hTask, DWORD *pdwTotalItemsInSearchResult, DWORD *pdwItemsReturned, DWORD *pdwResultBufferSize, PBYTE pbResultBuffer), (hTask, pdwTotalItemsInSearchResult, pdwItemsReturned, pdwResultBufferSize, pbResultBuffer))\
    XONAPI (HRESULT,                XOnlineCompetitionTopologySingleElimination, (DWORD dwTemplate, ULONGLONG qwCompetitionID, DWORD dwOriginEventTopologyID, DWORD dwRoundsForward, DWORD dwRoundsBackward, DWORD dwTopWidth, DWORD dwNumResultAttributeSpecs, const XONLINE_ATTRIBUTE_SPEC *pResultAttributeSpecs, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwTemplate, qwCompetitionID, dwOriginEventTopologyID, dwRoundsForward, dwRoundsBackward, dwTopWidth, dwNumResultAttributeSpecs, pResultAttributeSpecs, hWorkEvent, phTask))\
    XONAPI (HRESULT,                XOnlineCompetitionTopologySingleEliminationGetResults, (XONLINETASK_HANDLE hTask, PXONLINE_COMP_TOPOLOGY_SE_RESULTS *ppTopologyResults), (hTask, ppTopologyResults))\

#define XONQUERYSVCAPILIST() \
    XONAPI (HRESULT,                XOnlineQueryAdd, (DWORD dwUserIndex, ULONGLONG qwTeamId, DWORD dwDatasetId, DWORD dwNumAttributes, const XONLINE_ATTRIBUTE *pAttributes,HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, qwTeamId, dwDatasetId, dwNumAttributes, pAttributes, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineQueryAddGetResults, (XONLINETASK_HANDLE hTask, XENTITY_ID *pEntityId), (hTask, pEntityId)) \
    XONAPI (HRESULT,                XOnlineQueryUpdate, (DWORD dwUserIndex, ULONGLONG qwTeamId, DWORD dwDatasetId, DWORD dwProcIndex, DWORD dwNumAttributes, const XONLINE_ATTRIBUTE *pAttributes, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, qwTeamId, dwDatasetId, dwProcIndex, dwNumAttributes, pAttributes, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineQueryUpdateId, (DWORD dwUserIndex, ULONGLONG qwTeamId, DWORD dwDatasetId, DWORD dwProcIndex, XENTITY_ID entityId, DWORD dwNumAttributes, const XONLINE_ATTRIBUTE *pAttributes, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, qwTeamId, dwDatasetId, dwProcIndex, entityId, dwNumAttributes, pAttributes, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineQuerySearch, (DWORD dwDatasetId, DWORD dwProcIndex, DWORD dwPage, DWORD dwResultsPerPage, DWORD dwNumResultAttributeSpecs, const XONLINE_ATTRIBUTE_SPEC *pAttributeSpecs,DWORD dwNumAttributes, const XONLINE_ATTRIBUTE *pAttributes,HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwDatasetId, dwProcIndex, dwPage, dwResultsPerPage, dwNumResultAttributeSpecs, pAttributeSpecs, dwNumAttributes, pAttributes, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineQuerySearchGetResults, (XONLINETASK_HANDLE hTask, DWORD *pdwTotalResults, DWORD *pdwReturnedResults, DWORD *pdwResultsSize, PBYTE pbResults), (hTask, pdwTotalResults, pdwReturnedResults, pdwResultsSize, pbResults)) \
    XONAPI (DWORD,                  XOnlineQueryGetResultsBufferSize, (DWORD dwNumResults, DWORD dwNumSpecs, const XONLINE_ATTRIBUTE_SPEC *pSpecs), (dwNumResults, dwNumSpecs, pSpecs)) \
    XONAPI (HRESULT,                XOnlineQueryFindFromIds, (DWORD dwDatasetId, DWORD dwProcIndex, DWORD dwNumResultSpecs, const XONLINE_ATTRIBUTE_SPEC *pAttributeSpecs, DWORD dwNumEntityIds, const XENTITY_ID *pEntityIds, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwDatasetId, dwProcIndex, dwNumResultSpecs, pAttributeSpecs, dwNumEntityIds, pEntityIds, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineQueryFindFromIdsGetResults, (XONLINETASK_HANDLE hTask, DWORD *pdwReturnedResults, PVOID pResults), (hTask, pdwReturnedResults, pResults)) \
    XONAPI (HRESULT,                XOnlineQueryRemove, (DWORD dwUserIndex, ULONGLONG qwTeamId, DWORD dwDatasetId, DWORD dwProcIndex, DWORD dwNumAttributes, const XONLINE_ATTRIBUTE *pAttributes, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, qwTeamId, dwDatasetId, dwProcIndex, dwNumAttributes, pAttributes, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineQueryRemoveId, (DWORD dwUserIndex, ULONGLONG qwTeamId, DWORD dwDatasetId, XENTITY_ID entityId, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, qwTeamId, dwDatasetId, entityId, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineQuerySelect, (DWORD dwUserIndex, ULONGLONG qwTeamId, DWORD dwDatasetId, XENTITY_ID entityId, DWORD dwAction, DWORD dwNumAttributes, const XONLINE_ATTRIBUTE *pAttributes, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwUserIndex, qwTeamId, dwDatasetId, entityId, dwAction, dwNumAttributes, pAttributes, hWorkEvent, phTask)) \

#define XONTEAMSAPILIST() \
    XONAPI (HRESULT,                XOnlineTeamCreate, (IN DWORD dwUserIndex, IN const XONLINE_TEAM_PROPERTIES *pTeamInfo, IN const XONLINE_TEAM_MEMBER_PROPERTIES *pFirstTeamMemberInfo, IN DWORD dwMaxTeamMemberCount, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, pTeamInfo, pFirstTeamMemberInfo, dwMaxTeamMemberCount, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineTeamCreateGetResults, (IN XONLINETASK_HANDLE hTask, OUT XONLINE_TEAM *pTeam), (hTask, pTeam)) \
    XONAPI (HRESULT,                XOnlineTeamSetProperties, (IN DWORD dwUserIndex, IN XUID xuidTeam, IN const XONLINE_TEAM_PROPERTIES *pTeamInfo, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, xuidTeam, pTeamInfo, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineTeamDelete, (IN DWORD dwUserIndex, IN XUID  xuidTeam, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, xuidTeam, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineTeamMemberSetProperties, (IN DWORD dwUserIndex, IN XUID xuidTeam, IN XUID xuidTeamMember, IN const XONLINE_TEAM_MEMBER_PROPERTIES *pTeamMemberInfo, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, xuidTeam, xuidTeamMember, pTeamMemberInfo, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineTeamMemberRemove, (IN DWORD dwUserIndex, IN XUID xuidTeam, IN XUID xuidTeamMember, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, xuidTeam, xuidTeamMember, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineTeamEnumerate, (IN DWORD dwUserIndex, IN DWORD dwTeamCount, IN const XUID *pxuidTeams, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, dwTeamCount , pxuidTeams, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineTeamEnumerateByUserXUID, (IN DWORD dwUserIndex, IN XUID xuidUser, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, xuidUser, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineTeamEnumerateGetResults, (IN XONLINETASK_HANDLE hTask, OUT DWORD *pdwTeamCount, OUT XUID *pxuidTeams), (hTask, pdwTeamCount , pxuidTeams)) \
    XONAPI (HRESULT,                XOnlineTeamGetDetails, (IN XONLINETASK_HANDLE hTask, IN XUID xuidTeam, OUT XONLINE_TEAM *pTeamInfo), (hTask, xuidTeam, pTeamInfo)) \
    XONAPI (HRESULT,                XOnlineTeamMembersEnumerate, (IN DWORD dwUserIndex, IN XUID xuidTeam, IN DWORD dwFlags, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, xuidTeam, dwFlags, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineTeamMembersEnumerateGetResults, (IN XONLINETASK_HANDLE hTask, OUT DWORD *pdwTeamMemberCount, OUT XUID *pxuidTeamMembers), (hTask, pdwTeamMemberCount, pxuidTeamMembers)) \
    XONAPI (HRESULT,                XOnlineTeamMemberGetDetails, (IN XONLINETASK_HANDLE hTask, IN XUID xuidTeamMember, OUT XONLINE_TEAM_MEMBER *pTeamMemberInfo), (hTask, xuidTeamMember, pTeamMemberInfo)) \
    XONAPI (HRESULT,                XOnlineTeamSetFamilyTitleID, (IN DWORD dwTitleID), (dwTitleID)) \

#define XONPRESMSGAPILIST() \
    XONAPI (HRESULT,                XOnlinePresenceInit, (IN DWORD dwUserIndex, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlinePresenceAdd, (IN XONLINETASK_HANDLE hTask, IN DWORD dwGroupID, IN DWORD dwUserCount, IN XUID *pxuidUsers), (hTask, dwGroupID, dwUserCount, pxuidUsers)) \
    XONAPI (HRESULT,                XOnlinePresenceClear, (IN XONLINETASK_HANDLE hTask), (hTask)) \
    XONAPI (HRESULT,                XOnlinePresenceSubmit, (IN XONLINETASK_HANDLE hTask), (hTask)) \
    XONAPI (HRESULT,                XOnlinePresenceGetLatest, (IN XONLINETASK_HANDLE hTask, IN DWORD dwGroupID, IN DWORD dwUserPresenceBufferCount, OUT XONLINE_PRESENCE *pUserPresence), (hTask, dwGroupID, dwUserPresenceBufferCount, pUserPresence)) \
    XONAPI (HRESULT,                XOnlinePresenceGetTitleName, (IN XONLINETASK_HANDLE hTask, IN DWORD dwTitleID, IN DWORD dwLanguage, IN DWORD dwTitleNameSize, OUT LPWSTR wszTitleName), (hTask, dwTitleID, dwLanguage, dwTitleNameSize, wszTitleName)) \
    XONAPI (HRESULT,                XOnlineGameInviteSend, (IN DWORD dwUserIndex, IN DWORD dwPeerCount, IN const XUID *pxuidPeersToInvite, IN XNKID SessionID, IN DWORD dwFlags, IN XONLINE_MSG_HANDLE hMsg, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, dwPeerCount, pxuidPeersToInvite, SessionID, dwFlags, hMsg, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineGameInviteAnswer, (IN DWORD dwUserIndex, IN const XONLINE_GAMEINVITE_ANSWER_INFO *pGameInviteAnswerInfo, IN XONLINE_PEER_ANSWER_TYPE GameInviteAnswer, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, pGameInviteAnswerInfo, GameInviteAnswer, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineGameInviteRevoke, (IN DWORD dwUserIndex, IN DWORD dwPeerCount, IN const XUID *pxuidPeersToRevoke, IN XNKID SessionID, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, dwPeerCount, pxuidPeersToRevoke, SessionID, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineGameInviteGetLatestAccepted, (OUT XONLINE_LATEST_ACCEPTED_GAMEINVITE *pLatestAcceptedGameInvite), (pLatestAcceptedGameInvite)) \
    XONAPI (HRESULT,                XOnlineGameJoin, (IN DWORD dwUserIndex, IN const XONLINE_GAME_JOIN_INFO *pGameJoinInfo), (dwUserIndex, pGameJoinInfo)) \
    XONAPI (HRESULT,                XOnlineFriendsRequestEx, (IN DWORD dwUserIndex, IN XUID xuidToUser, IN XONLINE_MSG_HANDLE hMsg, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, xuidToUser, hMsg, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineFriendsRequestByNameEx, (IN DWORD dwUserIndex, IN LPCSTR lpUserName, IN XONLINE_MSG_HANDLE hMsg, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, lpUserName, hMsg, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineTeamMemberRecruit, (IN DWORD dwUserIndex, IN XUID xuidTeam, IN XUID xuidPeer, IN const XONLINE_TEAM_MEMBER_PROPERTIES *pPeerTeamMemberInfo, IN XONLINE_MSG_HANDLE hMsg, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, xuidTeam, xuidPeer, pPeerTeamMemberInfo, hMsg, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineTeamMemberRecruitByName, (IN DWORD dwUserIndex, IN XUID xuidTeam, IN LPCSTR lpPeerName, IN const XONLINE_TEAM_MEMBER_PROPERTIES *pPeerTeamMemberInfo, IN XONLINE_MSG_HANDLE hMsg, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, xuidTeam, lpPeerName, pPeerTeamMemberInfo, hMsg, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineTeamMemberAnswerRecruit, (IN DWORD dwUserIndex, IN XUID xuidTeam, IN XONLINE_PEER_ANSWER_TYPE RecruitAnswer, IN OPTIONAL HANDLE hWorkEvent, OUT PXONLINETASK_HANDLE phTask), (dwUserIndex, xuidTeam, RecruitAnswer, hWorkEvent, phTask)) \

#define XONTHROTTLEAPILIST() \
    XONAPI (HRESULT,                XOnlineThrottleSet, (DWORD dwServiceID, LPCSTR szThrottleTag, DWORD dwThrottleFlags, DWORD dwDelay), (dwServiceID, szThrottleTag, dwThrottleFlags, dwDelay)) \
    XONAPI (HRESULT,                XOnlineThrottleGet, (DWORD dwServiceID, LPCSTR szThrottleTag, DWORD *pdwThrottleFlags, DWORD *pdwDelay), (dwServiceID, szThrottleTag, pdwThrottleFlags, pdwDelay)) \

#define XONSTORAGEV3APILIST() \
    XONAPI (HRESULT,                XOnlineStorageSetFamilyTitleID, (DWORD dwTitleID), (dwTitleID)) \

#define XONGETNATTYPEAPILIST() \
    XONAPI (XONLINE_NAT_TYPE,       XOnlineGetNatType, (), ()) \

#define XONSTRINGAPILIST() \
    XONAPI (HRESULT,                XOnlineStringVerify, (WORD wNumStrings, LPCWSTR* ppwStrings, DWORD dwLanguage, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (wNumStrings, ppwStrings, dwLanguage, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineStringVerifyGetResults, (XONLINETASK_HANDLE hTask, WORD wNumResults, HRESULT *pResults), (hTask, wNumResults, pResults)) \
    XONAPI (HRESULT,                XOnlineStringLookupEx, (DWORD dwTitleID, WORD wNumStringIDs, DWORD *pdwStringIDs, DWORD dwLanguage, HANDLE hWorkEvent, PXONLINETASK_HANDLE phTask), (dwTitleID, wNumStringIDs, pdwStringIDs, dwLanguage, hWorkEvent, phTask)) \
    XONAPI (HRESULT,                XOnlineStringLookupGetResults, (XONLINETASK_HANDLE hTask, BYTE *pbBuffer, DWORD *pdwBufferSize, WCHAR **ppwszStrings, WORD *pwNumStrings), (hTask, pbBuffer, pdwBufferSize, ppwszStrings, pwNumStrings)) \


// If the compiler chokes on the following macro expansion, it means that one or more
// of the prototypes defined in this file is out of sync with the prototype in XONLINEAPILIST.

#undef  XONAPI
#define XONAPI(ret, fname, arglist, paramlist) XBOXAPI ret WINAPI fname arglist;
#undef  XONAPI_
#define XONAPI_(ret, fname, arglist, paramlist) XBOXAPI ret WINAPI fname arglist;

XONLINEAPILIST()
XONLIVESIGNAPILIST()
XONSTOREAPILIST()
XONGAMEDATAAPILIST()
XONMESSAGINGAPILIST()
XONSTATSV3APILIST()
XONARBITRATIONAPILIST()
XONCOMPETITIONAPILIST()
XONQUERYSVCAPILIST()
XONTEAMSAPILIST()
XONPRESMSGAPILIST()
XONTHROTTLEAPILIST()
XONSTORAGEV3APILIST()
XONGETNATTYPEAPILIST()
XONSTRINGAPILIST()


// ---------------------------------------------------------------------------------------
// CXOnline
// ---------------------------------------------------------------------------------------

#if defined(__cplusplus) && defined(XNETAPILIST)

class CXOnline : public CXNet
{
    friend class __single_inheritance CXo;

public:

    // Constructor -----------------------------------------------------------------------

    #if defined(_XBOX) || defined(XONLINE_FEATURE_VXBOX)
        __forceinline CXOnline(char *pszXbox = NULL) : CXNet(pszXbox) {}
        #define _XONAPI_ WINAPI
    #else
        __forceinline CXOnline(char *pszXbox = NULL) : CXNet(pszXbox) { _pXo = NULL; }
        __forceinline CXo *  GetXo()    { return(_pXo); }
        __forceinline CXo ** GetXoRef() { return(&_pXo); }
        #define _XONAPI_ CXOnline::
    #endif

    // API -------------------------------------------------------------------------------

    #undef  XONAPI
    #undef  XONAPI_

    #if defined(_XBOX) || defined(XONLINE_FEATURE_VXBOX)
        #define XONAPI(ret, fname, arglist, paramlist) __forceinline ret fname arglist { return(::fname paramlist); }
        #define XONAPI_(ret, fname, arglist, paramlist) __forceinline ret fname arglist { return(::fname paramlist); }
    #else
        #define XONAPI(ret, fname, arglist, paramlist) ret fname arglist;
        #define XONAPI_(ret, fname, arglist, paramlist) ret fname arglist;
    #endif

    XONLINEAPILIST()
    XONLIVESIGNAPILIST()
    XONSTOREAPILIST()
    XONGAMEDATAAPILIST()
    XONMESSAGINGAPILIST()
    XONSTATSV3APILIST()
    XONARBITRATIONAPILIST()
    XONCOMPETITIONAPILIST()
    XONQUERYSVCAPILIST()
    XONTEAMSAPILIST()
    XONPRESMSGAPILIST()
    XONTHROTTLEAPILIST()
    XONSTORAGEV3APILIST()
    XONGETNATTYPEAPILIST()
    XONSTRINGAPILIST()

    // Data ------------------------------------------------------------------------------

private:

    #if !defined(_XBOX) && !defined(XONLINE_FEATURE_VXBOX)
        CXo *   _pXo;
    #endif

};


#endif

//@@END_CLIENTONLY
//@@END_MSINTERNAL

#ifdef __cplusplus
}
#endif

#endif

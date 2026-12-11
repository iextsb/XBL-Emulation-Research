using System;

using xonline.common.service;


namespace xonline.common.protocol
{
    public class CreateDownloadQueueRequest : XRLObject2
    {
        public ulong userPuid;
        public byte nameLength;
        public ushort xmlLength;

        [WireInfo( SizeParam = "nameLength" )]
        public string name;

        [WireInfo( SizeParam = "xmlLength" )]
        public string xmlProperties;

        public override string Xrl
        {
            get { return "/Lists/CreateDownloadQueue.ashx"; }
        }
    }


    public class CreateDownloadQueueResponse : XRLObject2
    {
        public int queueId;
        public DateTime lastModified;

        public CreateDownloadQueueResponse( CreateListReply reply )
        {
            queueId = reply.listId;
            lastModified = reply.lastModified;
        }
    }


    public class ModifyDownloadQueueRequest : XRLObject2
    {
        public ulong userPuid;
        public int queueId;
        public DateTime lastModified;
        public ushort xmlLength;

        [WireInfo( SizeParam = "xmlLength" )]
        public string xmlProperties;

        public override string Xrl
        {
            get { return "/Lists/ModifyDownloadQueue.ashx"; }
        }
    }


    public class ModifyDownloadQueueResponse : XRLObject2
    {
        public DateTime lastModified;

        public ModifyDownloadQueueResponse( ModifyListReply reply )
        {
            lastModified = reply.lastModified;
        }
    }


    public class QueryDownloadQueuesRequest : XRLObject2
    {
        public ulong userPuid;
        public int queueId; // int.MinValue is wildcard
        public DateTime lastModified;
        public int pageSize;
        public int pageNum;
        public int orderDir;

        public override string Xrl
        {
            get { return "/Lists/QueryDownloadQueues.ashx"; }
        }
    }


    public class QueryDownloadQueuesResponse : XRLObject2
    {
        public ushort totalQueues = 0;
        public ushort numQueues = 0;

        [WireInfo( SizeParam = "numQueues" )]
        public ListInfo[] resultQueues = null;

        public QueryDownloadQueuesResponse( QueryListsReply reply )
        {
            totalQueues = reply.totalLists;
            resultQueues = reply.resultLists;
            if( resultQueues != null ) {
                numQueues = (ushort) resultQueues.Length;
            }
        }
    }


    public class GrantDownloadQueueAccessRequest : XRLObject2
    {
        public ulong userPuid;
        public int queueId;
        public ulong machinePuid;

        public override string Xrl
        {
            get { return "/Lists/GrantDownloadQueueAccess.ashx"; }  
        }
    }


/*
    public class GrantDownloadQueueAccessResponse : XRLObject2
    {
        public GrantDownloadQueueAccessResponse( GrantListAccessReply reply )
        {
        }
    }
*/


    public class RevokeDownloadQueueAccessRequest : XRLObject2
    {
        public ulong userPuid;
        public int queueId;
        public ulong machinePuid; // 0 is wildcard

        public override string Xrl
        {
            get { return "/Lists/RevokeDownloadQueueAccess.ashx"; }
        }
    }


/*
    public class RevokeDownloadQueueAccessResponse : XRLObject2
    {
        public RevokeDownloadQueueAccessResponse( RevokeListAccessReply reply )
        {
        }
    }
*/


    public class InsertDownloadItemsRequest : XRLObject2
    {
        public ulong userPuid;
        public int queueId;
        public DateTime lastModified;
        public ushort numItems;

        [WireInfo( SizeParam = "numItems" )]
        public ListItem[] items;

        public override string Xrl
        {
            get { return "/Lists/InsertDownloadItems.ashx"; }
        }
    }


    public class InsertDownloadItemsResponse : XRLObject2
    {
        public DateTime lastModified;

        public InsertDownloadItemsResponse( InsertItemsReply reply )
        {
            lastModified = reply.lastModified;
        }
    }


    public class DeleteDownloadItemsRequest : XRLObject2
    {
        public ulong userPuid;
        public int queueId;
        public DateTime lastModified;
        public ushort numIds;

        [WireInfo( SizeParam = "numIds" )]
        public Guid[] itemIds;

        public override string Xrl
        {
            get { return "/Lists/DeleteDownloadItems.ashx"; }
        }
    }


    public class DeleteDownloadItemsResponse : XRLObject2
    {
        public DateTime lastModified;

        public DeleteDownloadItemsResponse( DeleteItemsReply reply )
        {
            lastModified = reply.lastModified;
        }
    }


    public class ModifyDownloadItemsRequest : XRLObject2
    {
        public ulong userPuid;
        public int queueId;
        public DateTime lastModified;
        public ushort numItems;

        [WireInfo( SizeParam = "numItems" )]
        public ListItemMod[] items;

        public override string Xrl
        {
            get { return "/Lists/ModifyDownloadItems.ashx"; }
        }
    }


    public class ModifyDownloadItemsResponse : XRLObject2
    {
        public DateTime lastModified;

        public ModifyDownloadItemsResponse( ModifyItemsReply reply )
        {
            lastModified = reply.lastModified;
        }
    }


    public class QueryDownloadItemsRequest : XRLObject2
    {
        public ulong userPuid;
        public int queueId;
        public int pageSize;
        public int pageNum;
        public int orderDir;
        public ushort numIds;

        [WireInfo( SizeParam = "numIds" )]
        public Guid[] itemIds; // empty array is wildcard

        public override string Xrl
        {
            get { return "/Lists/QueryDownloadItems.ashx"; }
        }
    }


    public class QueryDownloadItemsResponse : XRLObject2
    {
        public ushort totalItems = 0;
        public DateTime lastModified = DateTime.MinValue;
        public ushort numItems = 0;

        [WireInfo( SizeParam = "numItems" )]
        public ListItem[] resultItems = null;

        public QueryDownloadItemsResponse( QueryItemsReply reply )
        {
            totalItems = reply.totalItems;
            lastModified = reply.lastModified;
            resultItems = reply.resultItems;
            if( resultItems != null ) {
                numItems = (ushort) resultItems.Length;
            }
        }
    }


    public class MoveDownloadItemsRequest : XRLObject2
    {
        public ulong userPuid;
        public int queueId;
        public DateTime lastModified;
        public ushort numIndices;

        [WireInfo( SizeParam = "numIndices" )]
        public ListItemIndex[] itemIndices;

        public override string Xrl
        {
            get { return "/Lists/MoveDownloadItems.ashx"; }
        }
    }


    public class MoveDownloadItemsResponse : XRLObject2
    {
        public DateTime lastModified;

        public MoveDownloadItemsResponse( MoveItemsReply reply )
        {
            lastModified = reply.lastModified;
        }
    }
}

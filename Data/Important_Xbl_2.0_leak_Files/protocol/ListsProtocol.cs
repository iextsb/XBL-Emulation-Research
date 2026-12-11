using System;

using xonline.common.service;


//--------------------------------------------------------------------------------
// NOTE:  changes to the WireData objects or to the Reply objects will impact classes in DownloadQueueProtocol.cs
//--------------------------------------------------------------------------------

namespace xonline.common.protocol
{
    public class ListInfo : WireData
    {
        public int listType;
        public int listId;
        public DateTime lastModified;
        public int totalItems;
        public byte nameLength;
        public ushort xmlLength;

        [WireInfo( SizeParam = "nameLength" )]
        public string name;

        [WireInfo( SizeParam = "xmlLength" )]
        public string xmlProperties;
    }


    public class ListItem : WireData
    {
        public Guid itemId;
        public short priority;
        public ushort xmlLength;

        [WireInfo( SizeParam = "xmlLength" )]
        public string xmlItem;
    }


    public class ListItemMod : WireData
    {
        public Guid itemId;
        public ushort xmlLength;

        [WireInfo( SizeParam = "xmlLength" )]
        public string xmlItem;
    }


    public class ListItemIndex : WireData
    {
        public Guid itemId;
        public short priority;
        public int index;
    }


    public class CreateListRequest : XRLObject2
    {
        public ulong userPuid;
        public int listType;
        public byte nameLength;
        public ushort xmlLength;

        [WireInfo( SizeParam = "nameLength" )]
        public string name;

        [WireInfo( SizeParam = "xmlLength" )]
        public string xmlProperties;

        public override string Xrl
        {
            get
            {
                return "/Lists/CreateList.ashx";
            }
        }
    }


    public class CreateListResponse : XRLObject2
    {
        public int listId;
        public DateTime lastModified;

        public CreateListResponse( CreateListReply reply )
        {
            listId = reply.listId;
            lastModified = reply.lastModified;
        }
    }


    public class CreateListReply
    {
        public uint status = HResult.S_OK;
        public int listId = int.MinValue;
        public DateTime lastModified = new DateTime( 1601, 1, 1, 0, 0, 0, DateTimeKind.Utc );
    }


    public class DeleteListRequest : XRLObject2
    {
        public ulong userPuid;
        public int listType;
        public int listId;

        public override string Xrl
        {
            get
            {
                return "/Lists/DeleteList.ashx";
            }
        }
    }


/*
    public class DeleteListResponse : XRLObject2
    {
        public DeleteListResponse( DeleteListReply reply )
        {
        }
    }
*/


    public class DeleteListReply
    {
        public uint status = HResult.S_OK;
    }


    public class ModifyListRequest : XRLObject2
    {
        public ulong userPuid;
        public int listType;
        public int listId;
        public DateTime lastModified;
        public ushort xmlLength;

        [WireInfo( SizeParam = "xmlLength" )]
        public string xmlProperties;

        public override string Xrl
        {
            get
            {
                return "/Lists/ModifyList.ashx";
            }
        }
    }


    public class ModifyListResponse : XRLObject2
    {
        public DateTime lastModified;

        public ModifyListResponse( ModifyListReply reply )
        {
            lastModified = reply.lastModified;
        }
    }


    public class ModifyListReply
    {
        public uint status = HResult.S_OK;
        public DateTime lastModified = new DateTime( 1601, 1, 1, 0, 0, 0, DateTimeKind.Utc );
    }


    public class QueryListsRequest : XRLObject2
    {
        public ulong userPuid;
        public int listType; // int.MinValue is wildcard
        public int listId; // int.MinValue is wildcard
        public DateTime lastModified;
        public int pageSize;
        public int pageNum;
        public int orderDir;

        public override string Xrl
        {
            get
            {
                return "/Lists/QueryLists.ashx";
            }
        }
    }


    public class QueryListsResponse : XRLObject2
    {
        public ushort totalLists = 0;
        public ushort numLists = 0;

        [WireInfo( SizeParam = "numLists" )]
        public ListInfo[] resultLists = null;

        public QueryListsResponse( QueryListsReply reply )
        {
            totalLists = reply.totalLists;
            resultLists = reply.resultLists;
            if( resultLists != null ) {
                numLists = (ushort) resultLists.Length;
            }
        }
    }


    public class QueryListsReply
    {
        public uint status = HResult.S_OK;
        public ushort totalLists = 0;
        public ListInfo[] resultLists = null;
    }


    public class GrantListAccessRequest : XRLObject2
    {
        public ulong userPuid;
        public int listType;
        public int listId;
        public ulong machinePuid;

        public override string Xrl
        {
            get
            {
                return "/Lists/GrantListAccess.ashx";
            }
        }
    }


/*
    public class GrantListAccessResponse : XRLObject2
    {
        public GrantListAccessResponse( GrantListAccessReply reply )
        {
        }
    }
*/


    public class GrantListAccessReply
    {
        public uint status = HResult.S_OK;
    }


    public class RevokeListAccessRequest : XRLObject2
    {
        public ulong userPuid;
        public int listType;
        public int listId;
        public ulong machinePuid; // 0 is wildcard

        public override string Xrl
        {
            get
            {
                return "/Lists/RevokeListAccess.ashx";
            }
        }
    }


/*
    public class RevokeListAccessResponse : XRLObject2
    {
        public RevokeListAccessResponse( RevokeListAccessReply reply )
        {
        }
    }
*/


    public class RevokeListAccessReply
    {
        public uint status = HResult.S_OK;
    }


    public class InsertItemsRequest : XRLObject2
    {
        public ulong userPuid;
        public int listType;
        public int listId;
        public DateTime lastModified;
        public ushort numItems;

        [WireInfo( SizeParam = "numItems" )]
        public ListItem[] items;

        public override string Xrl
        {
            get
            {
                return "/Lists/InsertItems.ashx";
            }
        }
    }


    public class InsertItemsResponse : XRLObject2
    {
        public DateTime lastModified;

        public InsertItemsResponse( InsertItemsReply reply )
        {
            lastModified = reply.lastModified;
        }
    }


    public class InsertItemsReply
    {
        public uint status = HResult.S_OK;
        public DateTime lastModified = new DateTime( 1601, 1, 1, 0, 0, 0, DateTimeKind.Utc );
    }


    public class DeleteItemsRequest : XRLObject2
    {
        public ulong userPuid;
        public int listType;
        public int listId;
        public DateTime lastModified;
        public ushort numIds;

        [WireInfo( SizeParam = "numIds" )]
        public Guid[] itemIds;

        public override string Xrl
        {
            get
            {
                return "/Lists/DeleteItems.ashx";
            }
        }
    }


    public class DeleteItemsResponse : XRLObject2
    {
        public DateTime lastModified;

        public DeleteItemsResponse( DeleteItemsReply reply )
        {
            lastModified = reply.lastModified;
        }
    }


    public class DeleteItemsReply
    {
        public uint status = HResult.S_OK;
        public DateTime lastModified = new DateTime( 1601, 1, 1, 0, 0, 0, DateTimeKind.Utc );
    }


    public class ModifyItemsRequest : XRLObject2
    {
        public ulong userPuid;
        public int listType;
        public int listId;
        public DateTime lastModified;
        public ushort numItems;

        [WireInfo( SizeParam = "numItems" )]
        public ListItemMod[] items;

        public override string Xrl
        {
            get
            {
                return "/Lists/ModifyItems.ashx";
            }
        }
    }


    public class ModifyItemsResponse : XRLObject2
    {
        public DateTime lastModified;

        public ModifyItemsResponse( ModifyItemsReply reply )
        {
            lastModified = reply.lastModified;
        }
    }


    public class ModifyItemsReply
    {
        public uint status = HResult.S_OK;
        public DateTime lastModified = new DateTime( 1601, 1, 1, 0, 0, 0, DateTimeKind.Utc );
    }


    public class QueryItemsRequest : XRLObject2
    {
        public ulong userPuid;
        public int listType;
        public int listId;
        public int pageSize;
        public int pageNum;
        public int orderDir;
        public ushort numIds;

        [WireInfo( SizeParam = "numIds" )]
        public Guid[] itemIds; // empty array is wildcard

        public override string Xrl
        {
            get
            {
                return "/Lists/QueryItems.ashx";
            }
        }
    }


    public class QueryItemsResponse : XRLObject2
    {
        public ushort totalItems = 0;
        public DateTime lastModified = new DateTime( 1601, 1, 1, 0, 0, 0, DateTimeKind.Utc );
        public ushort numItems = 0;

        [WireInfo( SizeParam = "numItems" )]
        public ListItem[] resultItems = null;

        public QueryItemsResponse( QueryItemsReply reply )
        {
            totalItems = reply.totalItems;
            lastModified = reply.lastModified;
            resultItems = reply.resultItems;
            if( resultItems != null ) {
                numItems = (ushort) resultItems.Length;
            }
        }
    }


    public class QueryItemsReply
    {
        public uint status = HResult.S_OK;
        public ushort totalItems = 0;
        public DateTime lastModified = new DateTime( 1601, 1, 1, 0, 0, 0, DateTimeKind.Utc );
        public ListItem[] resultItems = null;
    }


    public class MoveItemsRequest : XRLObject2
    {
        public ulong userPuid;
        public int listType;
        public int listId;
        public DateTime lastModified;
        public ushort numIndices;

        [WireInfo( SizeParam = "numIndices" )]
        public ListItemIndex[] itemIndices;

        public override string Xrl
        {
            get
            {
                return "/Lists/MoveItems.ashx";
            }
        }
    }


    public class MoveItemsResponse : XRLObject2
    {
        public DateTime lastModified;

        public MoveItemsResponse( MoveItemsReply reply )
        {
            lastModified = reply.lastModified;
        }
    }

    
    public class MoveItemsReply
    {
        public uint status = HResult.S_OK;
        public DateTime lastModified = new DateTime( 1601, 1, 1, 0, 0, 0, DateTimeKind.Utc );
    }
}

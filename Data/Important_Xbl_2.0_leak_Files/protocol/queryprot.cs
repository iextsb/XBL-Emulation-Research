/*==========================================================================
 *
 *  xqrywire.cs -- This module defines the wire protocol for query service apis
 *
 *  Copyright (C) Microsoft Corporation.  All Rights Reserved.
 *
 ***************************************************************************/

using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using xonline.common.service;


namespace xonline.common.protocol 
{

    //
    // Base data for QueryATtribute. This class is used for serialization and deserialization via XML
    // 
    public class QueryAttribute : WireData
    {
        public QueryAttribute() { }
        public QueryAttribute(uint id)
        {
            Id = id;
        }    
        public QueryAttribute(uint id, long l)
        {
            Id = id;
            lValue = l;
        }    
        public QueryAttribute(uint id, string str)
        {
            Id = id;
            strValue = str;
        }    
        public QueryAttribute(uint id, byte[] b)
        {
            Id = id;
            binValue = b;
        }    
        
        
        
        //
        // Data exposed to SOAP
        //
        [XmlAttribute]
        public uint Id;

        public object Value
        {
            get { return _value; }
            set { _value = value; } 
        }       


        //
        // Strongly typed accessors
        //
        [XmlIgnore]
        public long lValue
        {
            get { return (long)_value; }
            set { _value = value; } 
        }
        [XmlIgnore]
        public string strValue
        {
            get { return (string)_value; }
            set { _value = value; } 
        }
        [XmlIgnore]
        public byte[] binValue
        {
            get { return (byte[])_value; }
            set { _value = value; } 
        }
        

        //
        // Private data
        //
        protected object _value;
        
        
        //
        // Override default implementations of WireData methods for this class
        //
        public override WireData ReadStream(BinaryReader binaryReader)
        {
            int     len;
            
            Id = (uint)binaryReader.ReadInt32();          
            
            len = binaryReader.ReadInt32();

            switch(Id & XOn.X_ATTRIBUTE_DATATYPE_MASK)
            {
            case XOn.X_ATTRIBUTE_DATATYPE_INTEGER:
                lValue = binaryReader.ReadInt64();
                break;
            
            case XOn.X_ATTRIBUTE_DATATYPE_STRING:
                strValue = Encoding.UTF8.GetString(binaryReader.ReadBytes(len));
                break;
                
            case XOn.X_ATTRIBUTE_DATATYPE_BLOB:
                binValue = binaryReader.ReadBytes(len);
                break;
            
            default:
                throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.QUERY_BAD_PARAMETER, 
                    "Unrecgonized datatype: 0x" + (Id & XOn.X_ATTRIBUTE_DATATYPE_MASK).ToString("x") + "! attribute id: " + Id);
            }

			return this;                                
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {            
            binaryWriter.Write(Id);
                
            switch(Id & XOn.X_ATTRIBUTE_DATATYPE_MASK)
            {
            case XOn.X_ATTRIBUTE_DATATYPE_INTEGER:
                binaryWriter.Write((int)8);
                binaryWriter.Write(lValue);
                break;
                
            case XOn.X_ATTRIBUTE_DATATYPE_STRING:
                {
                    byte[] buf;
                    
                    buf = Encoding.UTF8.GetBytes(strValue);
                    binaryWriter.Write((int)buf.Length);
                    
                    //
                    // In .Net 2.0, attempting to write a 0 byte
                    // array to the HttpResponse stream results
                    // in an ArgumentOutOfRangeException thrown.
                    // As a result, a WireData object with an empty
                    // string as a member would fail to be written.
                    //
                    if (buf.Length > 0)
                    {
                        binaryWriter.Write(buf);
                    }
                }
                break;
                
            case XOn.X_ATTRIBUTE_DATATYPE_BLOB:
                binaryWriter.Write(binValue.Length);
                binaryWriter.Write(binValue);
                break;
            
            default:
                throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.QUERY_BAD_PARAMETER_1, 
                    "Unexpected datatype: 0x" + (Id & XOn.X_ATTRIBUTE_DATATYPE_MASK).ToString("x") + "! attribute id: " + Id);
            }
        }


        // 
        // Provide a formatted ToString method so that we can get good debug output in exceptions/events/logs
        //
        public override string ToString(int indent)
        {
            StringBuilder str = new StringBuilder();
            
            str.Append("\n" + "".PadLeft(indent) + "Id" + "=0x" + Id.ToString("x8"));                
            str.Append("\n" + "".PadLeft(indent) + "Value" + "=");
                
            switch(Id & XOn.X_ATTRIBUTE_DATATYPE_MASK)
            {
            case XOn.X_ATTRIBUTE_DATATYPE_INTEGER:
                str.Append(lValue);
                break;
                
            case XOn.X_ATTRIBUTE_DATATYPE_STRING:
                str.Append(strValue);
                break;
                
            case XOn.X_ATTRIBUTE_DATATYPE_BLOB:
                str.Append(ByteConvert.ToString(binValue));                    
                break;
            }
            
            return str.ToString();
        }
        
    }

    
    //
    // Structure Representing a single message property. 
    //  Maps to _XONLINE_ATTRIBUTE_SPEC, XONLINE_ATTRIBUTE_SPEC, *PXONLINE_ATTRIBUTE_SPEC in xonline.x
    //  
    public class QueryAttributeSpec : XRLObject2
    {
        public QueryAttributeSpec() { }
        public QueryAttributeSpec(uint id)
        {
            type = id;
        }    
        public QueryAttributeSpec(uint id, uint maxlen)
        {
            type = id;
            len = maxlen;
        }    
        
        
        [SoapElement(ElementName="type")]
        [WireInfo(HexString=true)]
        public uint type;

        [SoapElement(ElementName="len")]
        public uint len;
    }
    
    public class AddRequest : XRLObject2
    {
        public uint titleId;
        public ulong userId;
        public ulong teamId;
        public uint datasetId;
        
        [WireInfo(Max=XOn.XONLINE_QUERY_MAX_ATTRIBUTES)]
        public uint attribCount;

        [WireInfo(SizeParam="attribCount")]        
        public QueryAttribute[] attribs;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/xqry/Add.ashx";
            }
        }
    }
    
    

    public class AddResponse : XRLObject2
    {
        public ulong entityId;
    }
    
    
    public class SearchRequest : XRLObject2
    {
        public uint titleId;
        public uint datasetId;
        public uint procIndex;
        public uint page;
        public uint resultsPerPage;
        
        [WireInfo(Max=XOn.XONLINE_QUERY_MAX_SPECS)]
        public uint specCount;
        
        [WireInfo(Max=XOn.XONLINE_QUERY_MAX_ATTRIBUTES)]
        public uint attribCount;        

        [WireInfo(SizeParam="specCount")]        
        public QueryAttributeSpec[] specs;

        [WireInfo(SizeParam="attribCount")]        
        public QueryAttribute[] attribs;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/xqry/Search.ashx";
            }
        }        
    }

    
    public class SearchResponse : XRLObject2
    {
        public uint totalResults;
        public uint returnedResults;        // Number of "rows"
        
        public uint attribCount;            // Total attributes        

        [WireInfo(SizeParam="attribCount")]        
        public QueryAttribute[] attribs;
    }

    
    public class FindFromIdsRequest : XRLObject2
    {
        public uint titleId;
        public uint datasetId;
        public uint procIndex;
        
        [WireInfo(Max=XOn.XONLINE_QUERY_MAX_SPECS)]
        public uint specCount;
        
        [WireInfo(Max=10)]
        public uint idCount;

        [WireInfo(SizeParam="specCount")]        
        public QueryAttributeSpec[] specs;

        [WireInfo(SizeParam="idCount")]        
        public ulong[] entityIds;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/xqry/FindFromIds.ashx";
            }
        }
        
    }
    
    
    public class FindFromIdsResponse : XRLObject2
    {
        public uint returnedResults;

        public uint attribCount;            // Total attributes        

        [WireInfo(SizeParam="attribCount")]        
        public QueryAttribute[] attribs;
    }
    
    
    
    public class RemoveRequest : XRLObject2
    {
        public uint titleId = 0;
        public ulong userId = 0;
        public ulong teamId = 0;
        public uint datasetId = 0;
        public uint procIndex = 0;
        
        [WireInfo(Max=XOn.XONLINE_QUERY_MAX_ATTRIBUTES)]
        public uint attribCount;

        [WireInfo(SizeParam="attribCount")]        
        public QueryAttribute[] attribs;

        
        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/xqry/Remove.ashx";
            }
        }                
    }


    public class RemoveIdRequest : XRLObject2
    {
        public uint titleId = 0;
        public ulong userId = 0;
        public ulong teamId = 0;
        public uint datasetId = 0;
        public ulong entityId = 0;


        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/xqry/RemoveId.ashx";
            }
        }
    }

    
    public class SelectRequest : XRLObject2
    {
        public uint titleId;
        public ulong userId;
        public ulong teamId;
        public uint datasetId;
        public ulong entityId;
        public uint actionId;
        
        [WireInfo(Max=XOn.XONLINE_QUERY_MAX_ATTRIBUTES)]
        public uint attribCount;

        [WireInfo(SizeParam="attribCount")]        
        public QueryAttribute[] attribs;


        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/xqry/Select.ashx";
            }
        }
    }

    public class UpdateRequest : XRLObject2
    {
        public uint titleId;
        public ulong userId;
        public ulong teamId;
        public uint datasetId;
        public uint procIndex;        
        
        [WireInfo(Max=XOn.XONLINE_QUERY_MAX_ATTRIBUTES)]
        public uint attribCount;

        [WireInfo(SizeParam="attribCount")]        
        public QueryAttribute[] attribs;


        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/xqry/update.ashx";
            }
        }        
    }
    
    public class UpdateIdRequest : XRLObject2
    {
        public uint titleId;
        public ulong userId;
        public ulong teamId;
        public uint datasetId;
        public uint procIndex;
        public ulong entityId;
        
        [WireInfo(Max=XOn.XONLINE_QUERY_MAX_ATTRIBUTES)]
        public uint attribCount;

        [WireInfo(SizeParam="attribCount")]        
        public QueryAttribute[] attribs;


        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/xqry/UpdateId.ashx";
            }
        }        
    }
    
    public class QueryTimeWarpRequest : XRLObject2
    {
        public long offsetSeconds;


        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/xqry/timewarp.ashx";
            }
        }
    }

    
}




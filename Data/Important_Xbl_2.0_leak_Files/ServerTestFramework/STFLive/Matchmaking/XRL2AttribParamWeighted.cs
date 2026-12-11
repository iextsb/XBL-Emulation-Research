using System;
using System.IO;
using System.Net;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.LiveService;

namespace ServerTestFramework.LiveService.Matchmaking
{
    /// <summary>
    /// This class is basically a copy of XRL2AttribParam.  It could inherit, except that all the
    /// logic is really in constructors, and the write/readstream can't be reused either.
    /// </summary>
    public sealed class XRLXeAttribParamWeighted : XrlAttributeBase, IDeepCloneable
    {
        public float weight;
        public uint  attribParamID;
        public XRLXeAttribParamValue	aValue;

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(weight);
            binaryWriter.Write(attribParamID);
            aValue.WriteStream(binaryWriter);
        }

        public override uint CalculateSize()
        {
            const uint ATTRIBUTE_HEADER_SIZE = 8; //4 bytes for the attribParamID, 4 bytes for the weight.
            switch(attribParamID & Constants.X_ATTRIBUTE_DATATYPE_MASK)
            {
                case Constants.X_ATTRIBUTE_DATATYPE_INTEGER:
                    return (uint)ATTRIBUTE_HEADER_SIZE + 8;
                case Constants.X_ATTRIBUTE_DATATYPE_STRING:
                    return (uint)ATTRIBUTE_HEADER_SIZE + 2 + ((XRLXeStringValue)aValue).strValueLen;
                case Constants.X_ATTRIBUTE_DATATYPE_BLOB:
                    return (uint)ATTRIBUTE_HEADER_SIZE + 2 + ((XRLXeBlobValue)aValue).blobLen;
                case Constants.X_ATTRIBUTE_DATATYPE_NULL:
                    return (uint)ATTRIBUTE_HEADER_SIZE;
                default:
                    throw new Exception("Unknown datatype in attribute ID: 0x" + attribParamID.ToString("x"));
            }
        }

        // default constructor needs by readValue in wiredata.cs
        public XRLXeAttribParamWeighted()
        {
            attribParamID = 0;
            weight = 0;
            aValue = null;
        }

        public XRLXeAttribParamWeighted(uint ID, float weightValue, XRLXeAttribParamValue paramValue)
        {
            attribParamID = ID;
            weight = weightValue;
            aValue = (XRLXeAttribParamValue)paramValue.DeepClone();
        }

        // Overloaded constructors for easy wiredata param construction
        public XRLXeAttribParamWeighted(uint ID, float weightValue, int intValue)
        {
            attribParamID = ID;
            weight = weightValue;
            aValue = new XRLXeIntValue((long)intValue);
        }
        public XRLXeAttribParamWeighted(uint ID, float weightValue, uint intValue)
        {
            attribParamID = ID;
             weight = weightValue;
           aValue = new XRLXeIntValue((long)intValue);
        }
        public XRLXeAttribParamWeighted(uint ID, float weightValue, long intValue)
        {
            attribParamID = ID;
            weight = weightValue;
            aValue = new XRLXeIntValue((long)intValue);
        }
        public XRLXeAttribParamWeighted(uint ID, float weightValue, ulong intValue)
        {
            attribParamID = ID;
            weight = weightValue;
            aValue = new XRLXeIntValue((long)intValue);
        }
        public XRLXeAttribParamWeighted(uint ID, float weightValue, bool intValue)
        {
            attribParamID = ID;
            weight = weightValue;
            aValue = new XRLXeIntValue((long)(intValue ? 1 : 0));
        }
        public XRLXeAttribParamWeighted(uint ID, float weightValue, float floatValue)
        {
            attribParamID = ID;
            weight = weightValue;
            aValue = new XRLXeFloatValue(floatValue);
        }
        public XRLXeAttribParamWeighted(uint ID, float weightValue, double doubleValue)
        {
            attribParamID = ID;
            weight = weightValue;
            aValue = new XRLXeDoubleValue(doubleValue);
        }
        public XRLXeAttribParamWeighted(uint ID, float weightValue, string strValue)
        {
            attribParamID = ID;
            weight = weightValue;
            aValue = new XRLXeStringValue(strValue);
        }

        public XRLXeAttribParamWeighted(uint ID, float weightValue, byte[] binValue)
        {
            attribParamID = ID;
            weight = weightValue;
            aValue = new XRLXeBlobValue(binValue);
        }

        public object DeepClone()
        {
            // Start with a shallow clone to avoid WireData::.ctor
            XRLXeAttribParamWeighted clone = (XRLXeAttribParamWeighted)this.MemberwiseClone();
            //clone the reference object.
            clone.aValue = (XRLXeAttribParamValue)this.aValue.DeepClone();  
            return(clone);
        }

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            weight = binaryReader.ReadSingle();
            attribParamID = binaryReader.ReadUInt32();
            if ((attribParamID & Constants.X_ATTRIBUTE_DATATYPE_MASK) == Constants.X_ATTRIBUTE_DATATYPE_INTEGER) 
            {
                if((attribParamID & Constants.X_ATTRIBUTE_XE_SUBTYPE_MASK) == Constants.X_ATTRIBUTE_XE_SUBTYPE_UINT32 ||
                   ((attribParamID & Constants.X_ATTRIBUTE_XE_SUBTYPE_MASK) == Constants.X_ATTRIBUTE_XE_SUBTYPE_UINT64))
                    aValue = new XRLXeIntValue();
                else if((attribParamID & Constants.X_ATTRIBUTE_XE_SUBTYPE_MASK) == Constants.X_ATTRIBUTE_XE_SUBTYPE_FLOAT32)
                    aValue = new XRLXeFloatValue();
                else if((attribParamID & Constants.X_ATTRIBUTE_XE_SUBTYPE_MASK) == Constants.X_ATTRIBUTE_XE_SUBTYPE_FLOAT64)
                    aValue = new XRLXeDoubleValue();
                else if((attribParamID & Constants.X_ATTRIBUTE_XE_SUBTYPE_MASK) == Constants.X_ATTRIBUTE_XE_SUBTYPE_DATETIME)
                    aValue = new XRLXeDateTimeValue();
                else if((attribParamID & Constants.X_ATTRIBUTE_XE_SUBTYPE_MASK) == Constants.X_ATTRIBUTE_XE_SUBTYPE_CONTEXT)
                    aValue = new XRLXeIntValue();
            }
            else if ((attribParamID & Constants.X_ATTRIBUTE_DATATYPE_MASK) == Constants.X_ATTRIBUTE_DATATYPE_STRING)
            {
                aValue = new XRLXeStringValue();
            }
            else if ((attribParamID & Constants.X_ATTRIBUTE_DATATYPE_MASK) == Constants.X_ATTRIBUTE_DATATYPE_NULL)
            {
                aValue = new XRLXeNullValue();
            }
            aValue.ReadStream(binaryReader);
            return this;
        }
            
        public override string ToString() {
            return "attrib:0x" + attribParamID.ToString("X") + ", weight:" + weight + ", value:" + aValue.ToString();
        }

    }

}

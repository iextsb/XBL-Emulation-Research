using System.IO;

namespace xonline.common.service
{
    public class BinaryWriterWrapper:BinaryWriter
    {
	    public BinaryWriterWrapper(Stream s):base(s)
	    {
	    }

        public override void Write(byte [] arrData)
        {
    		if (null != arrData && 0 == arrData.Length)
    		{
                /*
                    The only case we want to handle is when the array is a Byte Array of 0 length
                    Because: Writing a zero length byte array into a HttpResponseStream in Dot Net 2.0 will throw an Argument Exception.
                             This does not happen in 1.1
                */
    			return;	
    		}

		    base.Write(arrData);
        }
    }
}

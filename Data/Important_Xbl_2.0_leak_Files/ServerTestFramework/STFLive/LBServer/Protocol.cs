using System;
using System.IO;
using System.Collections;
using System.Runtime.InteropServices;
using ServerTestFramework;
using System.Text;

namespace ServerTestFramework.LiveService.LBServer
{

	public class  msgTypes
	{
		// Low-level LBSP Message Ids
		public static short  ReqHello		=1;
		public static short  RepHello       = 2;
		public static short  BeginRequest	= 3;
		public static short  ReqProcCall    = 5;
		public static short  RepRowsetStart = 8;
		public static short  RepRowsetRow   = 9;
		public static short  RepRowsetEnd   = 11;
		public static short  RepMessage     = 12;
		public static short  EndRequest		= 13;
	}
		
	// All LBSP messages start with this header
	[StructLayout(LayoutKind.Sequential)]
	public class MsgHeader: WireData
	{
		// Size of the message in bytes including header
		public short wMsgSize;
    
		// Message type. One of the LbspId* constants
		public short wMsgType;

		public MsgHeader(){}

		public MsgHeader(short size, short type)
		{
			wMsgSize=(short)(4+size); // 4 is size of MsgHeader.
			wMsgType=type;
		}
	};


	// ReqHello
	// Sent by the client upon establishing a connection
	[StructLayout(LayoutKind.Sequential)]
	public class ReqHello:WireData
	{
		// hdr.wMsgType = ReqHello
		public MsgHeader hdr= null;

		// Size in bytes of clientName. Maximum size is LbspMaxClientName
		public short clientNameLen=0;
    
		// Client name. ANSI string. Not null terminated
		public byte[] clientName;
		public ReqHello(string clientname)
		{
			
			clientName= Encoding.ASCII.GetBytes(clientname);
			hdr = new MsgHeader((short)(2+clientName.Length),msgTypes.ReqHello);
		}
	};

	// RepHello
	// Sent by the server in response to a ReqHello
	[StructLayout(LayoutKind.Sequential)]
	public class RepHello:WireData
	{
		//hdr.wMsgType = LbspIdRepHello;
		public MsgHeader hdr= null;
		// Connection id assigned by the Leaderboard Server. The client should 
		// include the connection id on its error messages and logs.  
		public int dwCid=0;
		public RepHello()
		{
		}
	};

	// BeginRequest
	// Sent by the client to start a request
	[StructLayout(LayoutKind.Sequential)]
	public  class BeginRequest:WireData
	{
		// hdr.wMsgType = ReqBeginRequest
		public MsgHeader hdr;
    
		// This is an arbitrary id assigned by the client. It will be used by
		// the server in error messages. It has no other purpose.
		public int dwReqId;
    
		// Number of procedures in the request
		public short wProcCount;

		public BeginRequest(short ProcCount,int Reqid)
		{
			wProcCount= ProcCount;
			dwReqId= Reqid;
			hdr = new MsgHeader(6,msgTypes.BeginRequest);

		}
	};

	[StructLayout(LayoutKind.Sequential)]
	public  class EndRequest:WireData
	{
		public int dwReqId;
	};

	// ReqProcCall
	// A procedure in a request
	[StructLayout(LayoutKind.Sequential)]
	public class ProcCall:WireData
	{
		// hdr.wMsgType = LbspIdReqProcCall
		[WireInfo(Serialize=false)]
		public MsgHeader hdr= null;
    
		// The id of the server procedure 
		[WireInfo(Serialize=false)]
		public int dwProcId;
	
		// Number of parameters in rgParam
		[WireInfo(Serialize=false)]
		public short  ParamsLen;
	
		// Procedure parameters
		// (this array is part of this message and should be taken in 
		// consideration when specifying the size of the message in the header)
		[WireInfo(Serialize=false)]
		public ProcParam[] Params;

		[WireInfo(Serialize=false)]
		short PCount=0; 

		public ProcCall(int ProcID, short ParamCount)
		{
			dwProcId=ProcID;
			ParamsLen=ParamCount;
			Params = new ProcParam[ParamCount];

		}

		public void AddParam(byte data)
		{
			Params[PCount++]= new ProcParam(data);
		}

		public void AddParam(short data)
		{
			Params[PCount++]= new ProcParam(data);
		}

		public void AddParam(int data)
		{
			Params[PCount++]= new ProcParam(data);
		}
		public void AddParam(long data)
		{
			Params[PCount++]= new ProcParam(data);
		}
		public void AddParam(double data)
		{
			Params[PCount++]= new ProcParam(data);
		}
		public void AddParam(string data)
		{
			Params[PCount++]= new ProcParam(data);
		}

		
		override public void WriteStream(BinaryWriter writer)
		{
			MemoryStream tmp = new MemoryStream();
			BinaryWriter twriter= new BinaryWriter(tmp);

			twriter.Write(dwProcId);
			twriter.Write(ParamsLen);
			for(int i=0;i<Params.Length;i++)
				Params[i].WriteStream(twriter);
			hdr = new MsgHeader((short)tmp.Length,msgTypes.ReqProcCall);

			hdr.WriteStream(writer);
			writer.Write(tmp.ToArray());

		}
	};

	// response of ProcCall
	[StructLayout(LayoutKind.Sequential)]
	public class ProcCallResp:WireData
	{
		[WireInfo(Serialize=false)]
		public Message ErrMsg= null;
		[WireInfo(Serialize=false)]
		public ArrayList RowsetRows= new ArrayList();

		override public WireData ReadStream(BinaryReader reader)
		{
			// read header
			MsgHeader hr =(MsgHeader) new MsgHeader().ReadStream(reader);
			if(hr.wMsgType== msgTypes.RepMessage)
			{
				// error message recived.
				ErrMsg =(Message) new Message().ReadStream(reader);
				
			}
			else if(hr.wMsgType== msgTypes.RepRowsetStart)
			{
				while(true)
				{
					MsgHeader head = (MsgHeader)new MsgHeader().ReadStream(reader);
					if(head.wMsgType==msgTypes.RepRowsetRow)
					{
						RowsetRow tmp =(RowsetRow) new RowsetRow().ReadStream(reader);
						RowsetRows.Add(tmp);
					}
					else if (head.wMsgType==msgTypes.RepRowsetEnd)
					{
						break;
					}
					else
						throw new Exception("Invalid message Recived");
				}
			}
			else if(hr.wMsgType== msgTypes.EndRequest)
			{
				EndRequest tmp = (EndRequest)new EndRequest().ReadStream(reader);
				return null;
			}
			else
			{
				throw new Exception("Unexpected message recived #:"+hr.wMsgType.ToString());
			}
			
				return this;


		}
		
	};


	// response of ProcCall
	[StructLayout(LayoutKind.Sequential)]
	public class RowsetRow :WireData
	{
		public short rgColumnsLen;
		public ProcParam[] rgColumns;
	};

	[StructLayout(LayoutKind.Sequential)]
	public class Message :WireData
	{
		public int dwErrorId;
		public short textLen;
		public string text;

			
	};


	// ProcParam
	// A parameter in a procedure call
	[StructLayout(LayoutKind.Sequential)]
	public class ProcParam:WireData
	{
		// The type of the parameter. One of the LbspTypeId* constants.
		public byte bParamType;
		public Param pvalue= null;
		
		public ProcParam()
		{
		}

		public ProcParam(byte data)
		{
			bParamType =(byte)TypeID.Int8;
			pvalue = new ParamINT8(data);
 		}
		public ProcParam(short data)
		{
			bParamType =(byte)TypeID.Int16;
			pvalue = new ParamINT16(data);
 		}
		public ProcParam(int data)
		{
			bParamType =(byte)TypeID.Int32;
			pvalue = new ParamINT32(data);
		}
		public ProcParam(long data)
		{
			bParamType =(byte)TypeID.Int64;
			pvalue = new ParamINT64(data);
		}
		public ProcParam(double data)
		{
			bParamType =(byte)TypeID.Double;
			pvalue = new ParamDouble(data);
		}
		public ProcParam(string data)
		{
			bParamType =(byte)TypeID.String;
			pvalue = new ParamString(data);
		}


		override public WireData ReadStream(BinaryReader reader)
		{
			
			bParamType = reader.ReadByte();

			if((bParamType & (byte)TypeID.NullFlag) ==(byte)TypeID.NullFlag)
			{
				// parameter is null ignore it .
			}
			else
			{
				switch (bParamType)
				{
					case (byte)TypeID.Int8:
						pvalue = (Param)new ParamINT8().ReadStream(reader);
						break;
					case (byte)TypeID.Int16:
						pvalue = (Param)new ParamINT16().ReadStream(reader);
						break;
					case (byte)TypeID.Int32:
						pvalue = (Param)new ParamINT32().ReadStream(reader);
						break;
					case (byte)TypeID.Int64:
						pvalue = (Param)new ParamINT64().ReadStream(reader);
						break;
					case (byte)TypeID.Double:
						pvalue = (Param)new ParamDouble().ReadStream(reader);
						break;
					case (byte)TypeID.String:
						pvalue = (Param)new ParamString().ReadStream(reader);
						break;
				}
			}

			return this;
		}

		override public void WriteStream(BinaryWriter writer)
		{
			writer.Write(bParamType);
			if (pvalue != null)
				pvalue.WriteStream(writer);
		}

	}

	public enum TypeID
	{
		Int8	 = 0x01,
		Int16	 = 0x02,
		Int32	 = 0x03,
		Int64	 = 0x04,
		Double	 = 0x05,
		String	 = 0x06,
		NullFlag = 0x80

	}

	// This is the value of the parameter. The value type and its size on the 
	// wire depends entirely on bParamType. For example, if bParamType ==
	// LbspTypeIdInt16, then the size of the parameter on the wire is 
	// sizeof(bParamType) + sizeof(i16Param) == 3.
	[StructLayout(LayoutKind.Sequential)]
	public class Param:WireData
	{
	}

	[StructLayout(LayoutKind.Sequential)]
	public class ParamINT8:Param
	{
		public byte val;
		public ParamINT8(){}
		public ParamINT8(byte data)
		{
			val=data;
		}
	}

	[StructLayout(LayoutKind.Sequential)]
	public class ParamINT16:Param
	{
		public short val;
		public ParamINT16(){}
		public ParamINT16(short data)
		{
			val=data;
		}
	}

	[StructLayout(LayoutKind.Sequential)]
	public class ParamINT32:Param
	{
		public int val;
		public ParamINT32(){}
		public ParamINT32(int data)
		{
			val=data;
		}
	}

	[StructLayout(LayoutKind.Sequential)]
	public class ParamINT64:Param
	{
		public long val;
		public ParamINT64(){}
		public ParamINT64(long data)
		{
			val=data;
		}
	}
	
	[StructLayout(LayoutKind.Sequential)]
	public class ParamDouble:Param
	{
		public double val;
		public ParamDouble(){}
		public ParamDouble(double data)
		{
			val=data;
		}
	}

	[StructLayout(LayoutKind.Sequential)]
	public class ParamString:Param
	{
		[WireInfo(Serialize=false)]
		public string val;

		public ParamString(){}
		public ParamString(string data)
		{
			val=data;
		}
		override public WireData ReadStream(BinaryReader reader)
		{
			short len = reader.ReadInt16(); // length of the string 
			if(len>0)
			{
				byte[] bytes= reader.ReadBytes(len);
				val = new string(Encoding.ASCII.GetChars(bytes));
			}
			return this;
		}
		override public void WriteStream(BinaryWriter writer)
		{
			if(val.Length>0)
			{
				writer.Write((short)Encoding.ASCII.GetByteCount(val));
				writer.Write(Encoding.ASCII.GetBytes(val));
			}
			else
				writer.Write((short)0);
		}
	}








	
}

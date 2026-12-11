using System;
using System.Text;
using System.Collections;
using System.IO;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.Stats
{
	/// <summary>
	/// Summary description for XRLUnitReplace.
	/// </summary>
	/// 
	public class StatsProc
	{
		public StatsProcCall Proc= null;
		ushort _ProcID=0;
		public StatsProc(ushort ProcID)
		{
			_ProcID =ProcID;
		}
		
		public void  BuildStatsUnit(int lbid, ulong puid1,ulong puid2,ulong puid3,ulong puid4,short Depend_index,params object[] param)
		{
			StatsProcBuilder _Unit = new StatsProcBuilder(_ProcID);
			_Unit.AddParam(new StatParamPuid(puid1));
			_Unit.AddParam(new StatParamPuid(puid2));
			_Unit.AddParam(new StatParamPuid(puid3));
			_Unit.AddParam(new StatParamPuid(puid4));
			_Unit.AddParam(new StatParam(lbid));
			_Unit.AddParam(new StatParam(Depend_index));

			for(int i=0;i<param.Length;i++)
			{
				if(param[i] is byte)
				{
					_Unit.AddParam(new StatParam((byte)param[i]));
				}
				else if(param[i] is short)
				{
					_Unit.AddParam(new StatParam((short)param[i]));
				}
				else if(param[i] is ushort)
				{
					_Unit.AddParam(new StatParam((short)((ushort)param[i])));
				}
				else if(param[i] is int)
				{
					_Unit.AddParam(new StatParam((int)param[i]));
				}
				else if(param[i] is long)
				{
					_Unit.AddParam(new StatParam((long)param[i]));
				}
				else if(param[i] is double)
				{
					_Unit.AddParam(new StatParam((double)param[i]));
				}
				else if(param[i] is string)
				{
					_Unit.AddParam(new StatParam((string)param[i]));
				}
				else
				{
					throw new Exception("Invalid type of param[i]");
				}

			}
			Proc = _Unit.GetWireData();
		}

		

		public void  BuildPlayerStats(int lbid, ulong puid,short Depend_index,params object[] param)
		{
			StatsProcBuilder _Player = new StatsProcBuilder(_ProcID);
			_Player.AddParam(new StatParamPuid(puid));
			_Player.AddParam(new StatParam(lbid));
			_Player.AddParam(new StatParam(Depend_index));

			for(int i=0;i<param.Length;i++)
			{
				if(param[i] is byte)
				{
					_Player.AddParam(new StatParam((byte)param[i]));
				}
				else if(param[i] is short)
				{
					_Player.AddParam(new StatParam((short)param[i]));
				}
				else if(param[i] is ushort)
				{
					_Player.AddParam(new StatParam((short)((ushort)param[i])));
				}
				else if(param[i] is int)
				{
					_Player.AddParam(new StatParam((int)param[i]));
				}
				else if(param[i] is long)
				{
					_Player.AddParam(new StatParam((long)param[i]));
				}
				else if(param[i] is double)
				{
					_Player.AddParam(new StatParam((double)param[i]));
				}
				else if(param[i] is string)
				{
					_Player.AddParam(new StatParam((string)param[i]));
				}
				else
				{
					throw new Exception("Invalid type of param[i]");
				}

			}
			Proc = _Player.GetWireData();
		}


		public void  BuildMuSigmaStats(int lbid, short Depend_index,params object[] param)
		{
			StatsProcBuilder _Player = new StatsProcBuilder(_ProcID);
			_Player.AddParam(new StatParam(lbid));
			_Player.AddParam(new StatParam(Depend_index));

			for(int i=0;i<param.Length;i++)
			{
				if(param[i] is int)
				{
					_Player.AddParam(new StatParam((int)param[i]));
				}
				else if(param[i] is ulong)
				{
					_Player.AddParam(new StatParamPuid((ulong)param[i]));
				}
				else
				{
					throw new Exception("Invalid type of param[i]");
				}

			}

			Proc = _Player.GetWireData();
		}

        
        public void  BuildMuSigmaExStats(int lbid, short Depend_index,double beta, double tou, double drawProbability,params object[] param)
        {
            StatsProcBuilder _Player = new StatsProcBuilder(_ProcID);
            _Player.AddParam(new StatParam(lbid));
            _Player.AddParam(new StatParam(Depend_index));
             _Player.AddParam(new StatParam(beta));
             _Player.AddParam(new StatParam(tou));
             _Player.AddParam(new StatParam(drawProbability));

            for(int i=0;i+3<param.Length;i=i+4)
            {
                //user
                if(param[i] is ulong)
                {
                    _Player.AddParam(new StatParamPuid((ulong)param[i]));
                }
                else
                {
                    throw new Exception("Invalid type of param[i]");
                }
                // team
                if(param[i+1] is int)
                {
                    _Player.AddParam(new StatParam((int)param[i+1]));
                }
                else
                {
                    throw new Exception("Invalid type of param[i+1]");
                }
                   //score
                if(param[i+2] is int)
                {
                    _Player.AddParam(new StatParam((int)param[i+2]));
                }
                else
                {
                    throw new Exception("Invalid type of param[i+2]");
                }
               // partialplay flags
                if(param[i+3] is ulong)
                {
                    _Player.AddParam(new StatParam((long)(ulong)param[i+3]));
                }
                else if(param[i+3] == null)
                {
                    _Player.AddParam(new StatParam());
                }
                else
                {
                    throw new Exception("Invalid type of param[i+3]");
                }

            }

            Proc = _Player.GetWireData();
        }


		public void  BuildELOPlayer(int lbid, ulong puid1,ulong puid2,short Depend_index,params object[] param)
		{
			StatsProcBuilder _Player = new StatsProcBuilder(_ProcID);
			_Player.AddParam(new StatParamPuid(puid1));
			_Player.AddParam(new StatParamPuid(puid2));
			_Player.AddParam(new StatParam(lbid));
			_Player.AddParam(new StatParam(Depend_index));
			
			for(int i=0;i<param.Length;i++)
			{
				if(param[i] is byte)
				{
					_Player.AddParam(new StatParam((byte)param[i]));
				}
				else if(param[i] is short)
				{
					_Player.AddParam(new StatParam((short)param[i]));
				}
				else if(param[i] is ushort)
				{
					_Player.AddParam(new StatParam((short)((ushort)param[i])));
				}
				else if(param[i] is int)
				{
					_Player.AddParam(new StatParam((int)param[i]));
				}
				else if(param[i] is long)
				{
					_Player.AddParam(new StatParam((long)param[i]));
				}
				else if(param[i] is double)
				{
					_Player.AddParam(new StatParam((double)param[i]));
				}
				else if(param[i] is string)
				{
					_Player.AddParam(new StatParam((string)param[i]));
				}
				else
				{
					throw new Exception("Invalid type of param[i]");
				}

			}
			Proc = _Player.GetWireData();
		}


		public void  BuildELOUnits(int lbid, ulong[] unit1,ulong[] unit2,short Depend_index,params object[] param)
		{
			StatsProcBuilder _Player = new StatsProcBuilder(_ProcID);
			_Player.AddParam(new StatParamPuid(unit1[0]));
			_Player.AddParam(new StatParamPuid(unit1[1]));
			_Player.AddParam(new StatParamPuid(unit1[2]));
			_Player.AddParam(new StatParamPuid(unit1[3]));
			_Player.AddParam(new StatParamPuid(unit2[0]));
			_Player.AddParam(new StatParamPuid(unit2[1]));
			_Player.AddParam(new StatParamPuid(unit2[2]));
			_Player.AddParam(new StatParamPuid(unit2[3]));
			
			_Player.AddParam(new StatParam(lbid));
			_Player.AddParam(new StatParam(Depend_index));
			
			for(int i=0;i<param.Length;i++)
			{
				if(param[i] is byte)
				{
					_Player.AddParam(new StatParam((byte)param[i]));
				}
				else if(param[i] is short)
				{
					_Player.AddParam(new StatParam((short)param[i]));
				}
				else if(param[i] is ushort)
				{
					_Player.AddParam(new StatParam((short)((ushort)param[i])));
				}
				else if(param[i] is int)
				{
					_Player.AddParam(new StatParam((int)param[i]));
				}
				else if(param[i] is long)
				{
					_Player.AddParam(new StatParam((long)param[i]));
				}
				else if(param[i] is double)
				{
					_Player.AddParam(new StatParam((double)param[i]));
				}
				else if(param[i] is string)
				{
					_Player.AddParam(new StatParam((string)param[i]));
				}
				else
				{
					throw new Exception("Invalid type of param[i]");
				}

			}
			Proc = _Player.GetWireData();
		}

	

	}

	public class XUser
	{
		public ulong UserId;
		public ulong[] TeamPuidList;

		public XUser(ulong user, ulong[] teampuids)
		{
			UserId =user;
			TeamPuidList= teampuids;
		}
		
	}
	
	public class RequestBuilder
	{
		public	ArrayList StatsProcs = new ArrayList();
		protected uint m_title;
		public ulong[] Users= new ulong[4]{0,0,0,0};
		protected bool IsArbitrated= false;
		protected bool AppendTeamTicket= false;
		protected BundledAuthData     authData= null;
		protected byte[] key;
		private RandomEx keyGen;
		public RequestBuilder()
		{
			
		}
		public RequestBuilder(uint titleid, XUser[] users, bool Arbitrate, bool TeamTicket)
		{
			Builder(titleid,users,Arbitrate,TeamTicket);
		}

		public RequestBuilder(uint titleid, ulong[] users, bool Arbitrate, bool TeamTicket)
		{
			XUser[] temp= new XUser[users.Length];
			for(int i=0;i< users.Length;i++)
			{
				temp[i]= new XUser(users[i], null);
			}

			Builder(titleid,temp,Arbitrate,TeamTicket);
		}
		public void Builder(uint titleid, ulong[] users, bool Arbitrate, bool TeamTicket)
		{
			XUser[] temp= new XUser[users.Length];
			for(int i=0;i< users.Length;i++)
			{
				temp[i]= new XUser(users[i], null);
			}

			Builder(titleid,temp,Arbitrate,TeamTicket);
		}
		public void Builder(uint titleid, XUser[] users, bool Arbitrate, bool TeamTicket)
		{
			m_title=titleid;
			if(TeamTicket)
			{
				AppendTeamTicket= TeamTicket;
				
				keyGen = new RandomEx();
				key = new byte[16];
				keyGen.NextBytes(key);

			}
			if(Arbitrate)
			{
				IsArbitrated =Arbitrate;

				XUIDAndTrust[]      xuids = new XUIDAndTrust[users.Length];
				for(int i=0;i<users.Length;i++)
					xuids[i]=new XUIDAndTrust(users[i].UserId,0,0);
				authData = new BundledAuthData(titleid,xuids);
			}
			else
			{
				Users = new ulong[users.Length];
				for(int i=0;i< users.Length;i++)
				{
					Users[i]= users[i].UserId;
				}
				
			}
		}
		
		public RequestBuilder(uint titleid, ulong[] users, bool Arbitrate)
		{
			Builder(titleid,users,Arbitrate,false);
		}

		public void AddProcs(StatsProcCall procCall)
		{
			StatsProcs.Add(procCall);
		}

		public StatsPostReq  GetPostData()
		{
			StatsPostReq temp = new StatsPostReq();
			temp.Users =Users;
			temp.TitleID=m_title;
			temp.IsArbitrated=IsArbitrated;
			temp.AppendTeamTicket=AppendTeamTicket;
			temp.authData = authData;
			temp._key=key;

			StatsProcCall[]	ProcCalls = new StatsProcCall[StatsProcs.Count];
			for (int i=0;i<StatsProcs.Count;i++)
			{
				ProcCalls[i]=(StatsProcCall)StatsProcs[i];
			}
			temp.data= new StatsPostWireData(m_title,ProcCalls);

			return temp;
		}


	}

    // We don't use CSGInfo.ClientType directly, as we don't want to add an additional dependancy
    // on it to code which uses PostTOStatsFD() and StatsPostReq
    public enum PlatformBit
    {
        Xbox,
        Xenon,
        PC
    };

	public class StatReqBase
	{
		public ulong[] Users= new ulong[4]{0,0,0,0};
		public byte[] _key;
		public uint TitleID;
		public bool IsArbitrated = false;
		public bool AppendTeamTicket = false;
		public BundledAuthData  authData;
		
            //default all requests to Xenon requests.
        private PlatformBit _platformBit = PlatformBit.Xenon;
        public PlatformBit PlatformBit
        {
            get
            {
                return _platformBit;
            }

            set
            {
                _platformBit = value;
            }
        }

        public bool IsXenon
        {
            get
            {
                bool retVal = false;
                if (_platformBit == PlatformBit.Xenon)
                {
                    retVal = true;
                }
                else if (_platformBit != PlatformBit.Xbox)
                {
                    // If anyone is depending on IsXenon == false indicating that the platform is Xbox
                    // and this is not the case, we need to catch them sooner, rather than later.
                    throw new InvalidOperationException("IsXenon was queried with PlatformBit = " + _platformBit);
                }

                return retVal;
            }

            set
            {
                // Mimicing previous functionality
                if (value == true)
                {
                    _platformBit = PlatformBit.Xenon;
                }
                else
                {
                    throw new InvalidOperationException("Attempt to set the platform bit to Xbox!  Xbox platform is no longer supported.");
//                    _platformBit = PlatformBit.Xbox;
                }
            }
        }

		public virtual WireData GetWireData()
		{
			return null;
		}
		public virtual string GetServiceName()
		{
			return null;
		}
	}

	public class StatsPostReq :StatReqBase
	{
		public StatsPostWireData  data;
		public uint ExpErrOnPost=0;
		public uint ExpErrOnGet=0;
		public uint ExpErrOnEnum=0;
		public uint PorcindexUsedInVerify=0;
		
		

		public override WireData GetWireData()
		{
			return data;
		}
		public override string GetServiceName()
		{
			return "/xstats/statpost.ashx";
			
		}
	}
	public class StatsPostWireData: WireData
	{
		public uint		TitleID=0;
		public ushort	ProcCallsLen=0;
		public StatsProcCall[]	ProcCalls = null;

		public  StatsPostWireData(uint Titleid, StatsProcCall[]  procs)
		{
			TitleID=Titleid;
			ProcCalls =procs;
		}

		
		
	}



	public class StatsProcBuilder
	{
		public ushort ProcID;
		protected ArrayList Params = new ArrayList();

		public StatsProcBuilder(ushort Procid)
		{
			ProcID =Procid;
		}
		public void  AddParam(StatParam param)
		{
			Params.Add(param);
		}

		public StatsProcCall GetWireData()
		{

			StatParam[]	tempParams = new StatParam[Params.Count];
			for (int i=0;i<Params.Count;i++)
			{
				tempParams[i]=(StatParam)Params[i];
			}

			return new StatsProcCall(ProcID,tempParams);

		}

	}
	public  class StatsProcCall:WireData
	{
		public ushort ProcID;
		public ushort ParamsLen=0;
		public StatParam[] Params;

		public StatsProcCall(ushort Procid,StatParam[] sParams)
		{
			ProcID=Procid;
			Params=sParams;
			
		}
		
	}

	public class StatParam :WireData
	{
		public byte         _bParamType = 0;
		public object       _data = null;

		public StatParam()
		{
		}
        
		public override WireData ReadStream(BinaryReader reader)   
		{
			
			_bParamType = reader.ReadByte();
          
			switch(_bParamType)
			{
				case StatParamTypes.Int8:
					_data = (object) reader.ReadByte(); // BUGBUG: sign?
					break;
				case StatParamTypes.Int16:
					_data = (object) reader.ReadInt16();
					break;
				case StatParamTypes.Int32:
					_data = (object) reader.ReadInt32();
					break;
				case StatParamTypes.Int64:
					_data = (object) reader.ReadInt64();
					break;
				case StatParamTypes.Float:
					_data = (object) reader.ReadDouble();
					break;
				case StatParamTypes.Utf8string:
				{
					ushort strsize = reader.ReadUInt16();
                   
					if(strsize > ProtocolConstant.MaxUtf8StringParamSize)
					{
						throw new Exception( 
							"Utf8String parameter size greater than allowed max (" + 
							ProtocolConstant.MaxUtf8StringParamSize + ")");
					}

					_data = (object) Encoding.UTF8.GetString(reader.ReadBytes(strsize));
					break;
				}
				case StatParamTypes.Puid:
					_data = (object) reader.ReadUInt64();
					break;
                case StatParamTypes.Null:
                    reader.ReadByte();
                    break;
				default:
					throw new Exception( 
						"Invalid parameter type " + _bParamType.ToString());
			}
			return this;
		}

		
		public override void WriteStream(BinaryWriter writer)
		{
			
			writer.Write(_bParamType);
           
			switch(_bParamType)
			{
                case StatParamTypes.Null:
                     writer.Write((Byte) 0);
                    break;
				case StatParamTypes.Int8:
					writer.Write((byte)_data);
					break;
				case StatParamTypes.Int16:
					writer.Write((short)_data);
					break;
				case StatParamTypes.Int32:
					writer.Write((int)_data);
					break;
				case StatParamTypes.Int64:
					writer.Write((long)_data);
					break;
				case StatParamTypes.Float:
					writer.Write((double)_data);
					break;
				case StatParamTypes.Utf8string:
				{
					byte[] encstring = Encoding.UTF8.GetBytes((string)_data);
					writer.Write((ushort) encstring.Length);
					writer.Write(encstring);
					break;
				}
				case StatParamTypes.Puid:
					writer.Write((ulong)_data);
					break;
				default:
					throw new Exception(
						"Invalid parameter type " + _bParamType.ToString());
			}
		}

		public override string ToString()
		{
			return "("+_bParamType+")"+
				(_data == null ? "(null)" : _data.ToString()) + " ";
		}

		public StatParam(int udata)
		{
			_bParamType=StatParamTypes.Int32;
			_data =(object)udata;
		}
		public StatParam(short sdata)
		{
			_bParamType=StatParamTypes.Int16;
			_data =(object)sdata;
		}
		public StatParam(double ddata)
		{
			_bParamType=StatParamTypes.Float;
			_data =(object)ddata;
		}
		public StatParam(long ldata)
		{
			_bParamType=StatParamTypes.Int64;
			_data =(object)ldata;
		}
		public StatParam(byte bdata)
		{
			_bParamType=StatParamTypes.Int8;
			_data =(object)bdata;
		}
		public StatParam(string sdata)
		{
			_bParamType=StatParamTypes.Utf8string;
			_data =(object)sdata;
		}
	}

	public class StatParamPuid : StatParam
	{
		public StatParamPuid(ulong puid)
		{
			_bParamType=StatParamTypes.Puid;
			_data =(object)puid;
		}
	}
	public class StatContitions 
	{
		public const byte Equal				= 1;
		public const byte Greater			= 2;
		public const byte GreaterOREqual	= 3;
		public const byte Less		        = 4;
		public const byte LessOREqual       = 5;
		public const byte Exist			    = 6;
		public const byte NotExist          = 7;
		public const byte NotEqual          = 8;
	}

	public class StatParamTypes 
	{
		public const byte Null         = 0;
		public const byte Int8         = 1;
		public const byte Int16        = 2;
		public const byte Int32        = 3;
		public const byte Int64        = 4;
		public const byte Float        = 5;
		public const byte Utf8string   = 6;
		public const byte Puid         = 7;
	}
    
	
	public class StatProcIDs
	{
		public const ushort Replace     = 0x8001;
		public const ushort ReplaceUnit = 0x8002;
		public const ushort Add			= 0x8003;
		public const ushort AddUnit		= 0x8004;
		public const ushort Elo			= 0x8005;
		public const ushort EloUnit		= 0x8006;
		public const ushort CondPlayer		= 0x8007;
		public const ushort CondUnit		= 0x8008;
		public const ushort Min         = 0x8009;
		public const ushort Max         = 0x800B;
        public const ushort MuSigma     = 0x800D;
        public const ushort MuSigmaEx   = 0x800E;
		
	}

	public class ProtocolConstant
	{
		public const uint   MaxNicknameLength = 31;
		public const uint   MaxSpecsPerRequest = 101;
		public const uint   MaxSpecsPerSetDataRequest = 20;
		public const uint   MaxAttrPerSpec = 70;
		public const string AttachStorageDomain = "Stats";
        
		// BUGBUG: review V2 protocol parameters:
		public const uint   MaxProcedureCount = 64;
		public const uint   MaxUtf8StringParamSize = 1024;
		public const uint   MaxStatPostParamCount = 256;
		public const uint   MaxStatUnitGetSpecs   = 5;
	}



	//helper classes
	//Rapper for replace procedure
	public class StatsPlayerReplace:StatsProc
	{
		public StatsPlayerReplace():base(StatProcIDs.Replace)
		{
		}
		public StatsPlayerReplace(int lbid, ulong puid,short Depend_index,params object[] param):base(StatProcIDs.Replace)
		{
			BuildPlayerStats(lbid,puid,Depend_index,param);
		}
	
	}

	public class StatsPlayerMin:StatsProc
	{
		public StatsPlayerMin():base(StatProcIDs.Min)
		{
		}
		public StatsPlayerMin(int lbid, ulong puid,short Depend_index,params object[] param):base(StatProcIDs.Min)
		{
			BuildPlayerStats(lbid,puid,Depend_index,param);
		}
	
	}

	public class StatsPlayerMax:StatsProc
	{
		public StatsPlayerMax():base(StatProcIDs.Max)
		{
		}
		public StatsPlayerMax(int lbid, ulong puid,short Depend_index,params object[] param):base(StatProcIDs.Max)
		{
			BuildPlayerStats(lbid,puid,Depend_index,param);
		}
	
	}
	
	public class StatsUnitReplace:StatsProc
	{
		public StatsUnitReplace():base(StatProcIDs.ReplaceUnit)
		{
		}
		public StatsUnitReplace(int lbid, ulong[] members,short Depend_index,params object[] param):base(StatProcIDs.ReplaceUnit)
		{
			BuildStatsUnit(lbid,members[0],members[1],members[2],members[3],Depend_index,param);
		}
		public StatsUnitReplace(int lbid, ulong puid1,ulong puid2,ulong puid3,ulong puid4,short Depend_index,params object[] param):base(StatProcIDs.ReplaceUnit)
		{
			BuildStatsUnit(lbid,puid1,puid2,puid3,puid4,Depend_index,param);
		}
	
	}
	//Rapper for Increment procedure
	public class StatsUnitAdd:StatsProc
	{
		public StatsUnitAdd():base(StatProcIDs.AddUnit)
		{
		}
		public StatsUnitAdd(int lbid, ulong puid1,ulong puid2,ulong puid3,ulong puid4,short Depend_index,params object[] param):base(StatProcIDs.AddUnit)
		{
			BuildStatsUnit(lbid,puid1,puid2,puid3,puid4,Depend_index,param);
		}
	
	}

	public class StatsPlayerAdd:StatsProc
	{
		public StatsPlayerAdd():base(StatProcIDs.Add)
		{
		}
		public StatsPlayerAdd(int lbid, ulong puid,short Depend_index,params object[] param):base(StatProcIDs.Add)
		{
			BuildPlayerStats(lbid,puid,Depend_index,param);
		}
	
	}

	//Rapper for ELO procedure
	public class StatsUnitElo:StatsProc
	{
		public StatsUnitElo():base(StatProcIDs.EloUnit)
		{
		}

		public StatsUnitElo(int lbid ):base(StatProcIDs.EloUnit)
		{
			BuildELOUnits(lbid,new ulong[4]{501,502,0,0},new ulong[4]{606,602,0,0},0,new object[]{(double)1,(double).5,(double).5});
		}

		public StatsUnitElo(int lbid, ulong[] Unit1,ulong[] Unit2,short depend,params object[] param):base(StatProcIDs.EloUnit)
		{
			BuildELOUnits(lbid,Unit1,Unit2,depend,param);
		}
	
	}

	public class StatsPlayerElo:StatsProc
	{
		public StatsPlayerElo():base(StatProcIDs.Elo)
		{
		}
		public StatsPlayerElo(int lbid, ulong puid1,ulong puid2,params object[] param):base(StatProcIDs.Elo)
		{
			BuildELOPlayer(lbid,puid1,puid2,0,param);
		}
	
	}

	//Rapper for Conditional procedure
	public class ConditionalUnit:StatsProc
	{
		public ConditionalUnit():base(StatProcIDs.CondUnit)
		{
		}
		public ConditionalUnit(int lbid, ulong[] members,byte Condition,short StatID,object Value):base(StatProcIDs.CondUnit)
		{
			StatsProcBuilder _Condition = new StatsProcBuilder(StatProcIDs.CondUnit);
			for(int i=0;i<4;i++)
			{
				_Condition.AddParam(new StatParamPuid(members[i]));
			}
			_Condition.AddParam(new StatParam(lbid));
			_Condition.AddParam(new StatParam(Condition));
			_Condition.AddParam(new StatParam(StatID));

			if(Value is byte)
			{
				_Condition.AddParam(new StatParam((byte)Value));
			}
			else if(Value is short)
			{
				_Condition.AddParam(new StatParam((short)Value));
			}
			else if(Value is ushort)
			{
				_Condition.AddParam(new StatParam((short)((ushort)Value)));
			}
			else if(Value is int)
			{
				_Condition.AddParam(new StatParam((int)Value));
			}
			else if(Value is long)
			{
				_Condition.AddParam(new StatParam((long)Value));
			}
			else if(Value is double)
			{
				_Condition.AddParam(new StatParam((double)Value));
			}
			else if(Value is string)
			{
				_Condition.AddParam(new StatParam((string)Value));
			}
			else
			{
				throw new Exception("Invalid type of param[i]");
			}

			Proc = _Condition.GetWireData();


		}
	
	}

	public class ConditionalPlayer:StatsProc
	{
		public ConditionalPlayer():base(StatProcIDs.CondPlayer)
		{
		}
		public ConditionalPlayer(int lbid, ulong puid,byte Condition,short StatID,object Value):base(StatProcIDs.CondPlayer)
		{
			StatsProcBuilder _Condition = new StatsProcBuilder(StatProcIDs.CondPlayer);
			_Condition.AddParam(new StatParamPuid(puid));
			_Condition.AddParam(new StatParam(lbid));
			_Condition.AddParam(new StatParam(Condition));
			_Condition.AddParam(new StatParam(StatID));

			if(Value is byte)
			{
				_Condition.AddParam(new StatParam((byte)Value));
			}
			else if(Value is short)
			{
				_Condition.AddParam(new StatParam((short)Value));
			}
			else if(Value is ushort)
			{
				_Condition.AddParam(new StatParam((short)((ushort)Value)));
			}
			else if(Value is int)
			{
				_Condition.AddParam(new StatParam((int)Value));
			}
			else if(Value is long)
			{
				_Condition.AddParam(new StatParam((long)Value));
			}
			else if(Value is double)
			{
				_Condition.AddParam(new StatParam((double)Value));
			}
			else if(Value is string)
			{
				_Condition.AddParam(new StatParam((string)Value));
			}
			else
			{
				throw new Exception("Invalid type of param[i]");
			}

			Proc = _Condition.GetWireData();


		}
	
	}


	//Rapper for MuSigma
	public class StatsMuSigma:StatsProc
	{
		public StatsMuSigma():base(StatProcIDs.MuSigma)
		{
		}
		
		public StatsMuSigma(uint lbid, short Depend_index,params object[] param):base(StatProcIDs.MuSigma)
		{
			BuildMuSigmaStats((int)lbid,Depend_index,param);
		}
	
	}

    public class StatsMuSigmaEx:StatsProc
    {
        public StatsMuSigmaEx():base(StatProcIDs.MuSigmaEx)
        {
        }
		
        public StatsMuSigmaEx(uint lbid, short Depend_index,double beta, double tou, double drawProbability,params object[] param):base(StatProcIDs.MuSigmaEx)
        {
            BuildMuSigmaExStats((int)lbid,Depend_index,beta,tou,drawProbability,param);
        }
	
    }


	
}

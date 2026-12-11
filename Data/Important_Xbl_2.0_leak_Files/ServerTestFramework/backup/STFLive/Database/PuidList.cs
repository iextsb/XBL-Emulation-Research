using System;
using System.Collections;
using System.Threading;
using System.IO;
using ServerTestFramework.WebWidget;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
	public class PuidName
	{
		public ulong  Puid;
		public string GamerTag;
		public byte[] WebId = {};
		public PuidName(ulong puid, string gamerTag) : this( puid, gamerTag, null) {}
		public PuidName(ulong puid, string gamerTag, byte[] webId )
		{
			Puid=puid;
			GamerTag=gamerTag;
			if( WebId == null )
			{
				WebId = new byte[0];
			}
			else
			{
				WebId=webId;
			}
		}
		public override string ToString()
		{
			return "("+GamerTag+", "+Puid+")";
		}
	}

	public class PuidNameComparer : IComparer
	{
		int IComparer.Compare( object x, object y )
		{
			if( ((PuidName)x).Puid < ((PuidName)y).Puid )
			{
				return -1;
			}
			else if( ((PuidName)x).Puid > ((PuidName)y).Puid )
			{
				return 1;
			}
			else
			{
				return 0;
			}
		}
	}

	/// <summary>
	/// Maintains a cache of valid puids
	/// </summary>
	public class CPUIDList
	{
		static object			LockObject=new object();
		int						maxPuids;
		int						bufferSize=0;
		int						nextItem=0;
		PuidName				[]puidList;
		
		public PuidName this[ int index ]
		{
			get
			{
				if( (index >= puidList.Length) || (index < 0) )
				{
					throw new ArgumentOutOfRangeException( "index", index, "No such PuidName" );
				}
				return( puidList[ index ] );
			}
		}

		public PuidName	GetPuidName()
		{
			if (bufferSize==0)
			{
				throw new Exception("----- No stored puids ------");
			}
			
			PuidName ret;
			lock (LockObject)
			{
				ret=puidList[nextItem++];
				if (nextItem>=bufferSize)
					nextItem=0;
				if (ret.Puid==0)
					ConsoleX.WriteLine(CC.BLUE,"A very unexpected error has occurred in CPUIDList. I've been trying to track this one down. Email me: reljam");
			}
			return ret;
		}

		public ulong GetPuid()
		{
			return GetPuidName().Puid;
		}

		public string GetGamerTag()
		{
			return GetPuidName().GamerTag;
		}

		public int GetSize()
		{
			lock (LockObject)
			{
				return bufferSize;
			}
		}

		public bool IsLast()
		{
			return (nextItem==bufferSize-1);
		}			

		public void Reset()
		{
			nextItem=0;
		}

		public void	Add(ulong puid, string gamerTag)
		{
			Add( puid, gamerTag, null );
		}
		public void	Add(ulong puid, string gamerTag, byte[] webId )
		{
			lock (LockObject)
			{
				if (bufferSize==maxPuids)
				{
					int insertItem=nextItem-1;
					if (insertItem<0)
						insertItem=bufferSize-1;
					puidList[insertItem].Puid=puid;
					puidList[insertItem].GamerTag=gamerTag;
					puidList[insertItem].WebId=webId;
					return;
				}
				puidList[bufferSize++]=new PuidName(puid,gamerTag,webId);
			}
		}		

		public void Randomize()
		{
//			Array.Sort(puidList,0,bufferSize);
		}

		public void SortByPuid()
		{
			PuidNameComparer sorter = new PuidNameComparer();
			lock (LockObject)
			{
				Array.Sort( puidList, sorter );
			}
		}

		public void SetDefaultWebIds()
		{
			for( int i = 0; i < bufferSize; ++i )
			{
				puidList[i].WebId = WCUserAccount.PuidToWebID( puidList[i].Puid );
			}
		}
		
		public CPUIDList(int MaxPuids)
		{
			// 
			// TODO: Add constructor logic here
			//
			maxPuids=MaxPuids;
			puidList=new PuidName[maxPuids];
		}
	}
}

using System;

namespace ServerTestFramework.Database
{
	/// <summary>
	/// Maintains a cache of valid names
	/// </summary>
	public class NameList
	{
		object					LockObject=new object();
		const int				maxItems=5000;
		int						bufferSize=0;
		int						nextItem=0;
		string					[]List=new string[maxItems];
		public string			Get()
		{
			if (bufferSize==0)
			{
				Console.WriteLine("----- No stored puids ------");
				return "NoName";
			}
			string ret;
			lock (LockObject)
			{
				ret=List[nextItem++];
				if (nextItem>=bufferSize)
					nextItem=0;
			}
			return ret;
		}
		public void				Add(string s)
		{
			if (bufferSize==maxItems)
				throw new Exception("This list can only hold "+maxItems+" items!");
			lock (LockObject)
			{
				List[bufferSize++]=s;
			}
		}		

		public void				Randomize()
		{
			Array.Sort(List,0,bufferSize);
			int i;
			for (i=0; i<bufferSize; i++)
			{
				if (List[i]==null)
					Console.WriteLine("WHOOPS!");
			}
		}
	}
}

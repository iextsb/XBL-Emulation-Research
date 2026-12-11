
using System;
using System.IO;
using System.Collections;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.GI
{
	public class GIBlob : WireData
	{
		public uint             TitlePresence;
        public ushort           ContextsLen;
        public ushort           PropertiesLen;
        [WireInfo(SizeParam="ContextsLen")]
        public GIContext[]      Contexts;
        [WireInfo(SizeParam="PropertiesLen")]
        public GIProperty[]     Properties;

		// Containers to aid in blob building
		[WireInfo(Serialize=false)]	
		protected ArrayList 	contexts;
		[WireInfo(Serialize=false)]	
		protected ArrayList		properties;

		public GIBlob()
		{
			contexts = new ArrayList();
			properties = new ArrayList();
		}

		public void AddContext(uint id, uint value)
		{
			AddContext(new GIContext(id, value));
		}

		public void AddContext(GIContext gictx)
		{
			contexts.Add(gictx);
		}

		public void SetContext(uint id, uint value)
		{
			foreach(GIContext ctx in contexts)
			{
				if(ctx.Id == id)
				{
					ctx.Value = value;
				}
			}
		}
		
		public void AddProperty(GIProperty giprop)
		{
			properties.Add(giprop);
		}

		public void SetProperty(GIProperty giprop)
		{
			foreach(GIProperty p in properties)
			{
				if(p.Id == giprop.Id)
				{
					p.Value = giprop.Value;
				}
			}
		}

		public void Clear()
		{
			contexts.Clear();
			properties.Clear();

			// Clear serialized data
			TitlePresence = 0;
			ContextsLen = 0;
			Contexts = null;
			PropertiesLen = 0;
			Properties = null;
		}

		public byte[] GetBytes()
		{
			return GetBytes(true);
		}

		public byte[] GetBytes(bool checkSize)
		{
			ContextsLen = (ushort)contexts.Count;
			Contexts = (GIContext[])contexts.ToArray(typeof(GIContext));
			PropertiesLen = (ushort)properties.Count;
			Properties = (GIProperty[])properties.ToArray(typeof(GIProperty));
			
			// serialize members to binary stream
			MemoryStream stream = new MemoryStream(256);
			WriteStream(stream);

			if(checkSize && stream.Length > 256) 
			{
				throw new Exception("GIBlob cannot be larger than 256 bytes");
			}

			return stream.ToArray();
		}

		public void Compare(GIBlob blob)
		{
			ValueCheck.Test("PropertiesLen", PropertiesLen, blob.PropertiesLen);
			ValueCheck.Test("ContextsLen", ContextsLen, blob.ContextsLen);
			ValueCheck.Test("TitlePresence", TitlePresence, blob.TitlePresence);

			// Do memberwise compare of property and context arrays
			for(int i = 0; i < PropertiesLen; ++i)
			{
				GIProperty a = Properties[i];
				GIProperty b = blob.Properties[i];

				ValueCheck.Test("PropertyId #"+i, a.Id, b.Id);
				switch(a.Id & GITypes.XONLINE_STAT_DATATYPE_MASK)
				{
					case GITypes.XONLINE_STAT_FLOAT:
						ValueCheck.Test("fValue #"+i,  a.fValue, b.fValue);
						break;
					case GITypes.XONLINE_STAT_DATETIME:
						ValueCheck.Test("dtValue #"+i,  a.dtValue, b.dtValue);
						break;
					case GITypes.XONLINE_STAT_DOUBLE:
						ValueCheck.Test("dValue #"+i, a.dValue, b.dValue);
						break;
					case GITypes.XONLINE_STAT_LONG:
						ValueCheck.Test("nValue #"+i, a.nValue, b.nValue);
						break;
					case GITypes.XONLINE_STAT_LONGLONG:
						ValueCheck.Test("lValue #"+i, a.lValue, b.lValue);
						break;
					case GITypes.XONLINE_STAT_LPCWSTR:
						ValueCheck.Test("strValue #"+i, a.strValue, b.strValue);
						break;
				}
			}

			// Do memberwise compare of contexts
			for(int i=0; i<Contexts.Length; i++)
			{
				GIContext a = Contexts[i];
				GIContext b = blob.Contexts[i];

				ValueCheck.Test("ContextId #"+i, a.Id, a.Id);
				ValueCheck.Test("ContextValue #"+i, b.Value, b.Value);
			}
		}
	}
}



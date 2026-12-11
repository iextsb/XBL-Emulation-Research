using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.STFTools.ConfigFiles;

namespace ServerTestFramework.STFTools
{
    public partial class XLASTFactory
    {
        private const string GAME_TYPE_CONTEXT_ID = "0x0000800A";

        public void AddContexts(XboxLiveSubmissionProject xlast, int count, int maxValues)
        {
            for (int i = 1; i <= count; i++)
            {
                string id = AddContext(xlast);
                int values = _rnd.Next(1, maxValues + 1);

                for (int j = 1; j <= values; j++)
                {
                    AddContextValue(xlast, id, string.Format("Context{0:d3}Value{1:d3}",i, j));
                }
                if (values > 1)
                {
                    SetContextDefaultValue(xlast, id, (ushort)_rnd.Next(0, values));
                }
                else
                {
                    SetContextDefaultValue(xlast, id, 0);
                }
            }
        }

        public string AddContext(XboxLiveSubmissionProject xlast)
        {
            Context ctx = new Context();
            uint id = UInt32.Parse(xlast.GameConfigProject.Contexts.nextId.Substring(2), System.Globalization.NumberStyles.HexNumber);

            ctx.clsid = ContextCLSID;
            ctx.id = "0x" + id.ToString("X8");
            ctx.friendlyName = "Context" + id.ToString();
            ctx.stringId = AddString(xlast, ctx.friendlyName + " string.");
            ctx.defaultValue = 0;
            xlast.GameConfigProject.Contexts.Add(ctx);
            xlast.GameConfigProject.Contexts.nextId = "0x" + (id + 1).ToString("X8");
            return ctx.id;
        }

        public void AddContextValue(XboxLiveSubmissionProject xlast, string id, string name)
        {
            Context ctx = GetContext(xlast, id);
            if (ctx != null)
            {
                ContextValue ctxValue = new ContextValue();
                ctxValue.friendlyName = name;
                ctxValue.stringId = AddString(xlast, name + " String.");
                ctxValue.value = (ushort)ctx.Count;
                ctx.Add(ctxValue);
            }
        }

        public void SetContextDefaultValue(XboxLiveSubmissionProject xlast, string id, ushort defaultValue)
        {
            Context ctx = GetContext(xlast, id);
            if (ctx != null)
            {
                ctx.defaultValue = defaultValue;
            }
        }

        private Context GetContext(XboxLiveSubmissionProject xlast, string id)
        {
            foreach (Context ctx in xlast.GameConfigProject.Contexts)
            {
                if (string.Compare(ctx.id, id, true) == 0)
                    return ctx;
            }
            return null;
        }

        private void CreateContexts(XboxLiveSubmissionProject xlast)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            xlast.GameConfigProject.Contexts.clsid = ContextsCLSID;
            xlast.GameConfigProject.Contexts.nextId = "0x00000000";

            Context newCtx = new Context();
            newCtx.clsid = ContextCLSID;
            newCtx.id = GAME_TYPE_CONTEXT_ID;
            newCtx.defaultValue = 0;
            newCtx.friendlyName = "GAME_TYPE";
            newCtx.stringId = (ushort)XLASTDefaultString.X_STRINGID_GAMETYPE;

            ContextValue ctxValue = new ContextValue();
            ctxValue.friendlyName = "RANKED";
            ctxValue.stringId = (ushort)XLASTDefaultString.X_STRINGID_RANKED;
            ctxValue.value = 0;
            newCtx.Add(ctxValue);

            ctxValue = new ContextValue();
            ctxValue.friendlyName = "STANDARD";
            ctxValue.stringId = (ushort)XLASTDefaultString.X_STRINGID_STANDARD;
            ctxValue.value = 1;
            newCtx.Add(ctxValue);

            xlast.GameConfigProject.Contexts.Add(newCtx);
        }
    }
}

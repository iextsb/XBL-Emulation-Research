using System;
using System.Text;
using System.Collections;

namespace ServerTestFramework.Runner
{
    public class CommandLine
    {
        public class Switch
        {
            public string Name;
            public string[] Params = null;

            public Switch(string name)
            {
                Name = name;
            }

            //deliminates a switch over ',' and returns each piece
            public string[] GetSubParams(uint paramNum)
            {
                if (Params==null || paramNum>Params.Length) return null;

                string param=Params[paramNum];

                //number of sub-params is 1+number of commas in string
                uint commaCount=0;
                foreach (char c in param)
                {
                    if (c==',') ++commaCount;
                }

                string []subParams=new string[commaCount+1];
                for (uint i=0;i<subParams.Length;++i)
                    subParams[i]="";

                //break out the chunks
                int chunkNum=0;
                string curChunk="";
                foreach (char c in param)
                {
                    if (c==',')
                    {
                        subParams[chunkNum++]=curChunk;
                        curChunk="";
                    }
                    else
                        curChunk+=c;
                }
                subParams[chunkNum]=curChunk;

                return subParams;
            }

            //deliminates a switch over ',' then deliminates that over '=' and returns both halves of the pair
            public System.Collections.Generic.KeyValuePair<string,string>[] GetSubParamPairs(uint paramNum)
            {
                //get subparams
                string []subParams=GetSubParams(paramNum);

                if (subParams==null || subParams.Length==0)
                {
                    return null;
                }

                //break those up
                System.Collections.Generic.KeyValuePair<string,string> []pairs=new System.Collections.Generic.KeyValuePair<string,string>[subParams.Length];
                for (uint i=0; i<subParams.Length; ++i)
                {
                    if (!subParams[i].Contains("=")) //non-pair
                    {
                        pairs[i]=new System.Collections.Generic.KeyValuePair<string,string>(subParams[i],null);
                    }
                    else //pair
                    {
                        //break into key and value
                        string spKey="",spValue="";
                        bool hitEq=false;
                        foreach (char c in subParams[i])
                        {
                            if (!hitEq)
                            {
                                if (c=='=')
                                    hitEq=true;
                                else
                                    spKey+=c;
                            }
                            else
                            {
                                spValue+=c;
                            }
                        }

                        //
                        pairs[i]=new System.Collections.Generic.KeyValuePair<string,string>(spKey,spValue);
                    }
                }

                //
                return pairs;
            }
        }

        public bool HasSwitch(string name)
        {
            return Switches[name] != null;
        }

        public Hashtable Switches = new Hashtable();
        public string[] Params = null;
    }

    public class CommandLineParser
    {
        public class SwitchType
        {
            public string Name;
            public int NumArgs;
            public string ParamDescription;
            public string Description;
            public bool UsageVisible = true;
            public bool Shortcut = false;

            public SwitchType(string name, int numArgs, string paramDescription, string description)
            {
                Name = name;
                NumArgs = numArgs;
                ParamDescription = paramDescription;
                Description = description;
            }
        }

        private Hashtable switchTypes = new Hashtable();
        public string Usage;
        public string Notes;


        public CommandLineParser(string usage, string notes)
        {
            Usage = usage;
            Notes = notes;
        }

        public void AddSwitch(string name, int numArgs, string paramDescription, string description)
        {
            switchTypes[name] = new SwitchType(name, numArgs, paramDescription, description);
        }

        public void AddSwitch(string name, string description)
        {
            AddSwitch(name, 0, null, description);
        }

        public void AddSwitch(string name, int numArgs, string paramDescription, string description, bool shortcut)
        {
            SwitchType st = new SwitchType(name, numArgs, paramDescription, description);
            st.Shortcut = true;
            switchTypes[name] = st;

            st = new SwitchType(name, numArgs, paramDescription, description);
            st.UsageVisible = false;
            switchTypes[name.Substring(0, 1)] = st;
        }

        public void AddSwitch(string name, string description, bool shortcut)
        {
            AddSwitch(name, 0, null, description, shortcut);
        }

        public void AddSwitch(SwitchType st)
        {
            switchTypes[st.Name] = st;
        }

        public CommandLine Parse(string[] commandLine)
        {
            SwitchType whichSwitch;
            CommandLine cl = new CommandLine();
            ArrayList paramList = new ArrayList();
            for (int i = 0; i < commandLine.Length; i++)
            {
                string argument = commandLine[i];

                if (argument.StartsWith("-") || argument.StartsWith("/"))
                {
                    string command;
                    int valueMarker = argument.IndexOf(":");

                    // switches with value markers are a special case, they may only
                    // have one parameter value
                    if(valueMarker > 0)
                    {
                        command = argument.Substring(1, valueMarker-1).ToLower();

                        if(valueMarker == argument.Length-1)
                        {
                            throw new Exception("0 length value passed after value marker for paramter '" + command + "'");
                        }

                        whichSwitch = (SwitchType)switchTypes[command];
                        if(null == whichSwitch)
                        {
                            throw new Exception("Switch '/" + command + "' unknown.");
                        }

                        // Create the single value parameter
                        string commandValue = argument.Substring(valueMarker + 1);

                        if (cl.Switches.ContainsKey(whichSwitch.Name))
                        {
                            CommandLine.Switch s = (CommandLine.Switch)cl.Switches[whichSwitch.Name];

                            // very inefficient, but minimally impacting codewise
                            string[] newParams = new string[s.Params.Length + 1];
                            Array.Copy(s.Params, newParams, s.Params.Length);
                            newParams[s.Params.Length] = commandValue;

                            s.Params = newParams;
                        }
                        else
                        {
                            CommandLine.Switch s = new CommandLine.Switch(whichSwitch.Name);

                            s.Params = new string[1] { commandValue };
                            cl.Switches[s.Name] = s;
                        }

                        continue;
                    }
                    else
                    {
                        command = argument.Substring(1).ToLower();
                    }


                    whichSwitch = (SwitchType)switchTypes[command];
                    if (whichSwitch == null)
                    {
                        throw new Exception("Switch '/" + command + "' unknown.");
                    }
                    else
                    {
                        CommandLine.Switch s = new CommandLine.Switch(whichSwitch.Name);

                        if (whichSwitch.NumArgs > 0)
                        {
                            ArrayList switchParamList = new ArrayList();
                            for (int j = 0; j < whichSwitch.NumArgs; j++)
                                switchParamList.Add(commandLine[++i].ToLower());
                            s.Params = (string[])switchParamList.ToArray(typeof(string));
                        }

                        cl.Switches[s.Name] = s;
                    }
                }
                else
                {
                    paramList.Add(argument.ToLower());
                }
            }

            cl.Params = (string[])paramList.ToArray(typeof(string));
            return cl;
        }

        public string GetUsageMessage()
        {
            StringBuilder buffer = new StringBuilder(256);

            buffer.Append("Usage:\n");
            buffer.Append("  " + Usage + "\n");
            buffer.Append("  Options include:\n");

            foreach (SwitchType st in switchTypes.Values)
            {
                if (!st.UsageVisible)
                {
                    continue;
                }

                string name = st.Shortcut ? "(" + st.Name.Substring(0, 1) + ")" + st.Name.Substring(1) : st.Name;

                if (st.ParamDescription == null)
                {
                    buffer.Append("    -" + name.PadRight(16, ' ') + (st.Description == null ? "" : st.Description));
                    buffer.Append("\n");
                }
                else
                {
                    buffer.Append("    -" + name + " " + st.ParamDescription + "\n");
                    if (st.Description != null)
                    {
                        buffer.Append("                    " + st.Description + "\n");
                    }
                }
            }

            buffer.Append("\n" + "   " + Notes); 

            return buffer.ToString();
        }
    }
}

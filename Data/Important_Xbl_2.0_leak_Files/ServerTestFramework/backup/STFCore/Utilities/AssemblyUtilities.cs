using System;
using System.Reflection;

namespace ServerTestFramework.Utilities
{
    public class AssemblyUtils
    {
        public static bool DefaultToLoadingAssemblyDirectly=true;

        /// <summary> Uses DefaultToLoadingAssemblyDirectly to decide whether to load an assembly directly from a file like normal, or whether to load it into memory first to avoid a file lock. </summary>
        public static Assembly LoadAssemblyUsingDefaultMethod(string filename)
        {
            if (DefaultToLoadingAssemblyDirectly)
            {
                return Assembly.LoadFrom(filename);
            }
            else
            {
                return LoadAssemblyBytesAndReferences(filename);
            }
        }

        /// <summary> Loads the bytes for an assembly file then creates the assembly from that, so windows doesn't hold a lock on the file.  The referenced assemblies are then resolved like normal (which WILL lock those files).  The downside is this sometimes confuses debuggers. </summary>
        public static Assembly LoadAssemblyBytesAndReferences(string filename)
        {
            //grab the assembly and the debug symbol bytes
            byte []asmBytes=System.IO.File.ReadAllBytes(filename);
            byte []debugBytes=null;
            try
            {
                string ext=(new System.IO.FileInfo(filename)).Extension;
                if (ext.Length>0)
                {
                    string debugFilename=filename.Substring(0, filename.Length-ext.Length)+".pdb";
                    if (System.IO.File.Exists(debugFilename))
                    {
                        debugBytes=System.IO.File.ReadAllBytes(debugFilename);
                    }
                    else
                    {
                        CoreGlobal.RO.Warn(debugFilename+" does not exist to load symbols from.");
                    }
                }
            }
            catch (System.Exception e)
            {
                CoreGlobal.RO.Warn("Failed to load debug symbols for assembly "+filename+"\n"+e);
            }

            //load the assembly
            Assembly asm;
            if (debugBytes!=null)
            {
                asm=Assembly.Load(asmBytes, debugBytes);
            }
            else
            {
                asm=Assembly.Load(asmBytes);
            }

            //load any assemblies that it references normally (since this isn't automatic when an assembly is loaded from its bytes instead of from a file)
            foreach (AssemblyName refname in asm.GetReferencedAssemblies())
            {
                try
                {
                    Assembly.Load(refname);
                }
                catch (System.Exception e)
                {
                    CoreGlobal.RO.Warn("Unable to load assembly "+refname+" which is referenced by an assembly being loaded: "+filename+"\n"+e);
                }
            }

            return asm;
        }
    }
}

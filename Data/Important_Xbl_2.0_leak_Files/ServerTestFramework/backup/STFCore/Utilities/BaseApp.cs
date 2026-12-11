using System;
using System.Xml;
using System.IO;
using System.Text;
using System.Collections;
using ServerTestFramework;

namespace ServerTestFramework.Runner
{
    public abstract class BaseApp
    {
        protected CommandLineParser _CommandLineParser;
        protected CommandLine       _CommandLine;

        protected bool              _RunCrashed = false;
        public    bool              RunCrashed
        {
            get {return _RunCrashed;}
        }

        protected BaseApp()
        { 
            _CommandLineParser = new CommandLineParser("BaseApp", "");
        }

        protected abstract void ShowError(string title, string message);
        protected abstract void ShowMessage(string title, string message);
        protected abstract void ConfigureCommandLine();
        protected abstract void BeginApplication(StfXmlDoc config);

        protected void Run(string []args)
        {
            // Allow subclass to configure usage
            ConfigureCommandLine();

            // Parse out all of the specified arguments
			try
			{
				_CommandLine = _CommandLineParser.Parse(args);
			}
			catch (Exception e)
			{
                _RunCrashed = true;

                if (e.Message != null && e.Message != "")
                {
                    ShowError("Command line argument error", e.Message);
                }

                ShowMessage("Usage", _CommandLineParser.GetUsageMessage());

                // Skip config loading and application start
                goto lbDone;
			}

            // Load and merge all config files and call into specific implementation to begin
            // the actual application
            StfXmlDoc config = LoadXmlConfigFromCommandLine(); 

            try
            {
                BeginApplication(config);
            }
            catch(Exception ex)
            {
                _RunCrashed = true;
                ShowError("Application Error", ex.ToString());
            }

lbDone:
            return;
        }
      
        private StfXmlDoc LoadXmlConfigFromCommandLine()
        {
            StfXmlDoc config = new StfXmlDoc();
            string []files = GetFilesFromCommandLine("xml");
            
            // First try to load the default XML file
            try 
            {
                config.Load(CoreGlobal.DefaultConfigFile);
            }
            catch(Exception)
            {
                // TODO: this may not require any type of warning
                // if STF is robust enough to function without
                // a defauilt config, often this is not the case 
                // Console.WriteLine("Couldn't load default stf XML configuration: " + Global.DefaultConfigFile + ", Reason: " + ex.Message);
            }

            foreach (string file in files)
            {
                if (file.EndsWith(".xml"))
                {
                    try
                    {
                        config.Merge(new StfXmlDoc(file), "/stf");
                    }
                    catch (XmlException ex)
                    {
                        ShowError("Could not load XML document", "File: " + file + "\nReason: " + ex.Message);
                    }
                }
            }

            return config;
        }

        protected string[] GetFilesFromCommandLine(string extension)
        {
            extension = extension.ToUpper();
            ArrayList files = new ArrayList();

            foreach (string arg in _CommandLine.Params)
            {
                string pathName = Path.GetDirectoryName(arg);
                if (pathName == "")
                {
                    pathName = ".";
                }

                string fileName = Path.GetFileName(arg);
                foreach (string file in Directory.GetFiles(pathName, fileName))
                {
                    if(file.ToUpper().EndsWith(extension))
                    {
                        files.Add(file);
                    }
                }
            }

            return (string[])files.ToArray(typeof(string));
        }
    }
}

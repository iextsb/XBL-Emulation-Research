using System;
using System.Xml;

namespace ServerTestFramework.Utilities
{
	// Version 1.2
	// Added the ability to specify keywords in XML file that get substituted when
	// reading it.  For example, reading this node from a machine named foo:
	// <username>%MACHINE%\someguy</username>
	// will actually return foo\someguy.
	// 
	// The keywords that can be interpreted are:
	//  o %MACHINE% -- the user's machine
	//  o %USERNAME% -- the user's name
	//  o %USERDOMAIN% -- the user's domain
	//
	// Version 1.1.
	// This version adds the ability to set an environment variable that determines
	// which branch of the XML config file to read.  To do this you must set the
	// environ tag to autodetect and set XMLCONFIG_ENV to either the name of the
	// branch you want to use.
	// 
	// You can also override any behavior by using passing 
	//		xmlconfig:[environment_name]
	//	at the command line.
	// 
	// This class facilitates the reading of an XML config file that contains
	// data that depends on the enviroment that it is running againt.  For
	// example: usernames may be different in TestNet vs. PreProd vs. BVTNet,
	// etc.
	// 
	// The format of the XML file is expected to be as such:
	// <config>
	//      <environ>[EnvironmentName]</environ>
	//      <[EnvironmentName1]>
	//           <value1></value1>
	//           <value2></value2>
	//           <value3></value3>
	//      </[EnvironmentName1]>
	//      <[EnvironmentName2]>
	//           <value1></value1>
	//           <value2></value2>
	//           <value3></value3>
	//      </[EnvironmentName2]>
	// </config>
	//
	// A practical example would be:
	// <config>
	//      <environ>TestNet</environ>
	//      <TestNet>
	//           <username>TestUser</username>
	//      </TestNet>
	//      <PreProd>
	//           <username>PreProdUser</username>
	//      </PreProd>
	// </config>
	//
	// If you need to read data that's in the same file but not environment 
	// dependent, you can use the ReadNode method.
	// 
	// Note that at this time, it only read XML innertext and not any of
	// the properties.
	// 
	// email massloi with questions, comments, etc...
	public class XmlConfigFile
	{
		// P R I V A T E   M E M B E R S //////////////////////////////////////
		private XmlDocument _Doc = null;
		private string _Environment = null;

		// P U B L I C   M E M B E R S ////////////////////////////////////////

		/// <summary>
		/// Constructor reads in the config file and determines the environment
		/// to run on based on the "environ" tag
		/// </summary>
		/// <param name="Filename">name of the config file</param>
		public XmlConfigFile (string Filename)
		{
			// Load the file
			_Doc = new XmlDocument ();
			_Doc.Load (Filename);

			// Firstly, if the command xmlconfig:[environment] was passed to 
			// the command line, override what's in the XML file
			foreach (string sArg in Environment.GetCommandLineArgs ())
			{
				// Is it ours?
				if (sArg.IndexOf ("xmlconfig") != -1)
				{
					// Good, we got it.  Now split it at the :
					string [] sCommands = sArg.Split (":".ToCharArray ());

					// Set the environment
					_Environment = "/config/" + sCommands[1];
				}
			}

			// Do this if we have no command line args
			if (null == _Environment)
			{
				// Read in the environment
				XmlNode xmlEnvironment;
				string sEnvironment;
				xmlEnvironment = _Doc.SelectSingleNode ("/config/environ");
				if (null != xmlEnvironment)
					sEnvironment = xmlEnvironment.InnerText;
				else
					throw new XmlException ("Could not determine which environment to read");

				// Do we check the XMLCONFIG_ENV environment variable or use what
				// we already have?
				if (String.Compare (sEnvironment, 0, "autodetect", 0, sEnvironment.Length, true) == 0)
				{
					sEnvironment = Environment.GetEnvironmentVariable ("XMLCONFIG_ENV");
					if (null == sEnvironment)
						throw new XmlException ("XML file set to autodetect, but XMLCONFIG_ENV was not a valid environment variable");
				}
			
				// Create the environment path
				_Environment = "/config/" + sEnvironment;
			}
		}

		/// <summary>
		/// Accessor method used to read the needed data, it automatically takes care of
		/// reading from the right environment.  It's used like this:
		/// 
		/// XmlConfigFile Config = new Config ("MyConfigFile.xml");
		/// string SomeSetting = Config["/Auth/Username"];
		/// 
		/// </summary>
		public string this [string NodeName]
		{
			get
			{
				// make sure there's a leading '/'
				if (NodeName[0] != '/')
					NodeName = "/" + NodeName;
				return ReadNode (_Environment + NodeName);
			}
		}

		/// <summary>
		/// Method used to read the needed data
		/// </summary>
		/// <param name="NodeName">name of the config file</param>
		/// <returns>The node's inner text</returns>
		public string ReadNode (string NodeName)
		{
			// Make sure that the XmlDocument's intialized and loaded
			if (null == _Doc)
				throw new XmlException ("XmlConfigFile not intialized");

			// Read in the wanted node
			XmlNode xmlData = _Doc.SelectSingleNode (NodeName);
			if (null == xmlData)
				throw new XmlException ("Cannot read " + NodeName + " in " + _Environment);
			else
				return _Parse (xmlData.InnerText);
		}

		/// <summary>
		/// Searches the given string for following keywords and substitutes them:
		///  o %MACHINE% -- the user's machine
		///  o %USERNAME% -- the user's name
		///  o %USERDOMAIN% -- the user's domain
		/// </summary>
		/// <param name="InnerText"></param>
		/// <returns></returns>
		protected string _Parse (string InnerText)
		{
			// Computer Name?
			if (InnerText.IndexOf ("%MACHINE%") > -1)
			{
				InnerText = InnerText.Replace ("%MACHINE%", Environment.MachineName);
			}

			// User Name?
			if (InnerText.IndexOf ("%USERNAME%") > -1)
			{
				InnerText = InnerText.Replace ("%USERNAME%", Environment.UserName);
			}

			// User Domain?
			if (InnerText.IndexOf ("%USERDOMAIN%") > -1)
			{
				InnerText = InnerText.Replace ("%USERDOMAIN%", Environment.UserDomainName);
			}

			// Done
			return InnerText;
		}
	}
}
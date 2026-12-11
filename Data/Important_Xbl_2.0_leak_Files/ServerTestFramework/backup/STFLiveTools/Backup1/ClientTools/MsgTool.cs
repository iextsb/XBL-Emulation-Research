using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using ServerTestFramework.Utilities;
using System.Collections;

namespace ServerTestFramework.STFTools
{
    /// <summary>
    /// Utility class for running MsgTool.
    /// </summary>
    public class MsgTool
    {
        const string DefaultMsgToolPath = @"D:\webroot\xbltools";

        private ProcessWrapper _MsgToolProcess;
        
        public MsgTool()
        {
            _MsgToolProcess = new ProcessWrapper("MsgTool", Path.Combine(DefaultMsgToolPath, "MsgTool.exe"));
        }

        public MsgTool(string toolPath) : this()
        {
            _MsgToolProcess.ExecutablePath = Path.GetFullPath(toolPath);
        }

        /// <summary>
        /// Gets or sets path to MsgTool
        /// </summary>
        public string MsgToolPath
        {
            get { return _MsgToolProcess.ExecutablePath; }
            set { _MsgToolProcess.ExecutablePath = value; }
        }

        /// <summary>
        /// Gets the output text from the most recent run of MsgTool.
        /// </summary>
        public string Output
        {
            get { return _MsgToolProcess.Output; }
        }


        /// <summary>
        /// Adds a string to the table.
        /// </summary>
        /// <param name="stringID">ID of the string to be added</param>
        /// <param name="text">The text of the string in the appropriate language.</param>
        /// <param name="lang">The language of this instance of the message.</param>
        /// <remarks> Command Line: 
        /// MSGTOOL /addstring /id:[id] /text:[text] /lang:[language]<br/> 
        /// You must add a string to the table before you send it via SystemMessage, UserMessage,
        /// or TitleMessage since these take the ID of the string.<br/>
        /// Msgtool generates the following for this command line:
        /// D:\msgtool /addstring /id:50001 /text:"This is a test." /lang:1
        /// <code>
        /// Adding string - id:50001,lang:1,text:This is a test.
        /// String Service address 10.20.1.5:11020
        /// String Service address 10.20.1.5:11020
        /// 
        /// 
        /// String added successfully.
        /// 
        /// </code></remarks>
        public void AddString(uint stringID, string text, StringLanguage lang)
        {
            string args = String.Format("/addstring /id:{0} /text:\"{1}\" /lang:{2}", stringID, text, (int)lang);
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }

        // MSGTOOL /addsystemmsg /id:[id] /expiration:[expiration] /recommended
        /// <summary>
        /// Sends a string to all users when they sign in their language or the default.
        /// Has the recommended option for sending to Xbox 1.
        /// </summary>
        /// <param name="stringID">ID of the string to be sent</param>
        /// <param name="expiration">When this message will expire from the server</param>
        /// <param name="recommended">Xbox 1 setting.  No effect on Xbox 360</param>
        /// <remarks>Add system message generates the following output from the command line:
        /// msgtool /addsystemmsg /id:50001 /expiration:"5/17/2006"
        /// <code>
        /// Checking for existence of string 50001...
        /// Adding system message - id:50001,expiration:5/17/2006
        /// System message added successfully.
        /// 
        /// </code>
        /// </remarks>
        public void SendSystemMsg(uint stringID, string expiration, bool recommended)
        {
            string args = String.Format("/addsystemmsg /id:{0} /expiration:{1}", stringID, expiration);
            if (recommended)
            {
                args=String.Concat(args, " /recommended");
            }
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }

        /// <summary>
        /// Sends a string to all users when they sign in their language or the default.
        /// Defaults as required on Xbox1.
        /// </summary>
        /// <param name="stringID">ID of the string to be sent</param>
        /// <param name="expiration">When this message will expire from the server</param>
        /// <remarks>Command Line: MSGTOOL /addsystemmsg /id:[id] /expiration:[expiration]<br/>
        /// Adds the specified string to the table to be sent to all users.
        /// Add system message generates the following output from the command line:
        /// msgtool /addsystemmsg /id:50001 /expiration:"5/17/2006"
        /// <code>
        /// Checking for existence of string 50001...
        /// Adding system message - id:50001,expiration:5/17/2006
        /// System message added successfully.
        /// 
        /// </code>
        /// </remarks>
        public void SendSystemMsg(uint stringID, string expiration)
        {
            string args = String.Format("/addsystemmsg /id:{0} /expiration:{1}", stringID, expiration);
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }

        // MSGTOOL /enumsysmsg
        /// <summary>
        /// Enumerate all the System Messages in the queue
        /// </summary>
        /// <returns>MessageEntries collection of the sent messages</returns>
        /// <remarks>
        /// Return is formatted like this: (Blank line appears to be output before and after.
        /// <code>
        ///     
        /// Enumerating System Messages...
        /// 
        /// TitleID, MsgID, Sent, ExpireDate, Description
        /// 0, 1074107393, 5/16/2006 10:45:58 PM, 5/16/2006 11:59:58 PM, Xbox Live
        ///
        /// End Enumeration.
        ///         
        /// </code> OR <code>
        ///       
        /// Enumerating System Messages...
        /// There were no messages in the system message queue.
        ///        
        /// </code>                                         */
        /// </remarks>
        public MessageEntries EnumSystemMsg()
        {
            MessageEntries sysMsgs = new MessageEntries();

            if (_MsgToolProcess.Run("/enumsysmsg") != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
            String[] output=_MsgToolProcess.Output.Split('\n');
            if (output[2] == "There were no messages in the system message queue.")
            {
                return sysMsgs;
            }
            int idx = 4;
            while (idx < output.Length && output[idx].Trim() != "")
            {
                sysMsgs.Add(new MessageEntry(output[idx]));
                idx++;
            }
            
            return sysMsgs;
        }

        // MSGTOOL /addtitlemsg /id:[id] /title:[titleid] /expiration:[expiration] [/recommended]
        /// <summary>
        /// Sends a message to all users of a specified title
        /// </summary>
        /// <param name="stringID">ID of previously added string to be sent</param>
        /// <param name="titleID">TitleID</param>
        /// <param name="expiration">Expiration date of the message</param>
        /// <remarks>The following was generated from this command line: msgtool /addtitlemsg /id:50001 /title:0xFFFE07D0 /expiration:"5/20/2006"
        /// <code>
        /// Checking for existence of string 50001...
        /// Adding title message - title:0xFFFE07D0,id:50001,expiration:5/20/2006
        /// Title message added successfully.
        /// 
        /// </code>
        /// </remarks>
        public void SendTitleMsg(uint stringID, uint titleID, string expiration)
        {
            string args = String.Format("/addtitlemsg /id:{0} /title:0x{1:x} /expiration:{2}", stringID, titleID, expiration);
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }
        /// <summary>
        /// Sends a message to all users of a specified title
        /// </summary>
        /// <param name="stringID">ID of previously added string to be sent</param>
        /// <param name="titleID">TitleID</param>>
        /// <param name="expiration">Expiration date of the message</param>
        /// <param name="recommended">Xbox1 recommended message or required</param>
        /// <remarks>The following was generated from this command line: msgtool /addtitlemsg /id:50001 /title:0xFFFE07D0 /expiration:"5/20/2006"
        /// <code>
        /// Checking for existence of string 50001...
        /// Adding title message - title:0xFFFE07D0,id:50001,expiration:5/20/2006
        /// Title message added successfully.
        /// 
        /// </code>
        /// </remarks>
        public void SendTitleMsg(uint stringID, uint titleID, string expiration, bool recommended)
        {
            string args = String.Format("/addtitlemsg /id:{0} /title:0x{1:x} /expiration:{2}", stringID, titleID, expiration);
            if (recommended)
            {
                args=String.Concat(args, " /recommended");
            }
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }

        // MSGTOOL /enumtitlemsg /title:[titleid]
        /// <summary>
        /// Enumerate all the System Messages in the queue
        /// </summary>
        /// <returns>MessageEntries collection of the sent messages</returns>
        /// <remarks>
        /// Return is formatted like this: (Blank line appears to be output before and after.
        /// <code>
        ///     
        /// Enumerating System Messages...
        /// 
        /// TitleID, MsgID, Sent, ExpireDate, Description
        /// 0, 1074107393, 5/16/2006 10:45:58 PM, 5/16/2006 11:59:58 PM, Xbox Live
        ///
        /// End Enumeration.
        ///         
        /// </code> OR <code>
        ///       
        /// Enumerating System Messages...
        /// There were no messages in the system message queue.
        ///        
        /// </code>                                         */
        /// </remarks>
        public MessageEntries EnumTitleMsg(uint titleID)
        {
            MessageEntries titleMsgs = new MessageEntries();
            
            if (_MsgToolProcess.Run(String.Format("/enumtitlemsg /title:0x{0:x}",titleID)) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
            String[] output=_MsgToolProcess.Output.Split('\n');
            if (output[2] == "There were no messages in the system message queue.")
            {
                return titleMsgs;
            }
            int idx = 4;
            while (idx < output.Length && output[idx].Trim() != "")
            {
                titleMsgs.Add(new MessageEntry(output[idx]));
                idx++;
            }
            return titleMsgs;
        }

        // MSGTOOL /deletemsg /id:[id] /title:[[titleid | 0]]
        /// <summary>
        /// Deletes a message that was added with the Send functions
        /// </summary>
        /// <param name="messageID">ID of the message.  This is returned from the enumMsg methods</param>
        /// <param name="titleID">TitleID of the Message.  Use 0 for system messages</param>
        /// <remarks>
        /// The following message is output, no matter if the message is deleted, the titleID or the Message isn't found.
        /// <code>
        /// System or title message was successfully deleted or revoked.
        /// 
        /// </code>
        /// </remarks>
        public void DeleteMsg(uint messageID, uint titleID)
        {
            string args;
            if (titleID == 0)
            {
                args = String.Format("/deletemsg /id:{0} /title:0", messageID);
            }
            else
            {
                args = String.Format("/deletemsg /id:{0} /title:0x{1:x}", messageID, titleID);
            }
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }

        // MSGTOOL /revokemsg /id:[id] /title:[[titleid | 0]]
        /// <summary>
        /// Revokes a message that was added with the Send functions.  Removes any sent instances as well.
        /// </summary>
        /// <param name="messageID">ID of the message.  This is returned from the enumMsg methods</param>
        /// <param name="titleID">TitleID of the Message.  Use 0 for system messages</param>
        /// <remarks>
        /// The following was generated using this command line: msgtool /revokemsg /id:1074107393 /title:0
        /// <code>
        /// System or title message was successfully deleted or revoked.
        /// 
        /// </code>
        /// This same output is generated even if the id does not exist.
        /// </remarks>
        public void RevokeMsg(uint messageID, uint titleID)
        {
            string args;
            if (titleID == 0)
            {
                args = String.Format("/revokemsg /id:{0} /title:0", messageID);
            }
            else
            {
                args = String.Format("/revokemsg /id:{0} /title:0x{1:x}", messageID, titleID);
            }
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }

        // MSGTOOL /addusermsg /id:[id] [ /user:[puid] | /usertag:[tag] ] /expiration:[expiration] [/recommended]
        /// <summary>
        /// Adds a message for a specified User by PUID
        /// </summary>
        /// <param name="stringID">ID of String to be sent to user</param>
        /// <param name="userPUID">User's PUID</param>
        /// <param name="expiration">Message Expiration Date</param>
        /// <remarks>
        /// The following output was generated from this command line: msgtool /addusermsg /id:50001 /user:2533274801615275 /expiration:"5/24/2006" /recommended
        /// <code>
        /// Checking user information ...
        /// Checking for existence of string 50001...
        /// Adding user message - user:2533274801615275,id:50001,expiration:5/24/2006
        /// User message added successfully.
        /// 
        /// </code>
        /// </remarks>
        public void SendUserMsg(uint stringID, ulong userPUID, string expiration)
        {
            string args = String.Format("/addtitlemsg /id:{0} /user:{1} /expiration:{2}", stringID, userPUID, expiration);
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }
        /// <summary>
        /// Send a message for specified user on XBox 1 setting recommended by PUID
        /// </summary>
        /// <param name="stringID">ID of String to be sent to user</param>
        /// <param name="userPUID">User's PUID</param>
        /// <param name="expiration">Message Expiration Date</param>
        /// <param name="recommended">XBox 1 switch to make recommended or required</param>
        /// <remarks>
        /// The following output was generated from this command line: msgtool /addusermsg /id:50001 /usertag:coerwyn /expiration:"5/24/2006"
        /// <code>
        /// Checking user information ...
        /// Checking for existence of string 50001...
        /// Adding user message - user:2533274801615275,id:50001,expiration:5/24/2006
        /// User message added successfully.
        /// 
        /// </code>
        /// </remarks>
        public void SendUserMsg(uint stringID, ulong userPUID, string expiration, bool recommended)
        {
            string args = String.Format("/addtitlemsg /id:{0} /user:{1} /expiration:{2}", stringID, userPUID, expiration);
            if (recommended)
            {
                args=String.Concat(args, " /recommended");
            }
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }
        /// <summary>
        /// Adds a message for a specified User by GamerTag
        /// </summary>
        /// <param name="stringID">ID of String to be sent to user</param>
        /// <param name="gamerTag">User's GamerTag</param>
        /// <param name="expiration">Message Expiration Date</param>
        /// <remarks>
        /// The following output was generated from this command line: msgtool /addusermsg /id:50001 /usertag:coerwyn /expiration:"5/24/2006"
        /// <code>
        /// Checking user information ...
        /// Checking for existence of string 50001...
        /// Adding user message - user:2533274801615275,id:50001,expiration:5/24/2006
        /// User message added successfully.
        /// 
        /// </code>
        /// </remarks>
        public void SendUserMsg(uint stringID, string gamerTag, string expiration)
        {
            string args = String.Format("/addusermsg /id:{0} /usertag:{1} /expiration:{2}", stringID, gamerTag, expiration);
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }
        /// <summary>
        /// Send a message for specified user on XBox 1 setting recommended by PUID
        /// </summary>
        /// <param name="stringID">ID of String to be sent to user</param>
        /// <param name="gamerTag">User's PUID</param>
        /// <param name="expiration">Message Expiration Date</param>
        /// <param name="recommended">XBox 1 switch to make recommended or required</param>
        /// <remarks>
        /// The following output was generated from this command line: msgtool /addusermsg /id:50001 /usertag:coerwyn /expiration:"5/24/2006"
        /// <code>
        /// Checking user information ...
        /// Checking for existence of string 50001...
        /// Adding user message - user:2533274801615275,id:50001,expiration:5/24/2006
        /// User message added successfully.
        /// 
        /// </code>
        /// </remarks>
        public void SendUserMsg(uint stringID, string gamerTag, string expiration, bool recommended)
        {
            string args = String.Format("/addusermsg /id:{0} /usertag:{1} /expiration:{2}", stringID, gamerTag, expiration);
            if (recommended)
            {
                args=String.Concat(args, " /recommended");
            }
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }

        // MSGTOOL /enumusermsg [ /user:[puid] | /usertag:[tag] ]
        /// <summary>
        /// Enumerates the messages for a user from their PUID
        /// </summary>
        /// <param name="puid">PUID of the user</param>
        /// <returns>A collection of UserMessages</returns>
        /// <remarks>The following was returned by the command line: msgtool /enumusermsg /user:2533274801615275
        /// <code>
        /// Checking user information ...
        /// 
        /// SenderID, SentTime, MessageID, MFlg, SenderTitleID, ExpireDate
        /// 0, 5/22/2006 4:52:24 PM, 2, 1, 4294836224, 5/24/2006 12:00:24 AM
        /// 
        /// End Enumeration.
        /// 
        /// </code>
        /// </remarks>
        public UserMessages EnumUserMsg(ulong puid)
        {
            UserMessages userMsgs = new UserMessages();
            
            if (_MsgToolProcess.Run(String.Format("/enumusermsg /user:{0}",puid)) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
            String[] output=_MsgToolProcess.Output.Split('\n');
            if (output[1] == "There were no messages in this user's message queue.")
            {
                return userMsgs;
            }
            int idx = 3;
            while (idx < output.Length && output[idx].Trim() != "")
            {
                userMsgs.Add(new UserMessage(output[idx]));
                idx++;
            }
            return userMsgs;
        }

        /// <summary>
        /// Returns a list of user messages from a specified gamerTag
        /// </summary>
        /// <param name="gamerTag">User's gamertag</param>
        /// <returns>Collection of UserMessages</returns>
        /// <remarks>The following was returned by the command line: msgtool /enumusermsg /usertag:coerwyn
        /// <code>
        /// Checking user information ...
        /// 
        /// SenderID, SentTime, MessageID, MFlg, SenderTitleID, ExpireDate
        /// 0, 5/22/2006 4:52:24 PM, 2, 1, 4294836224, 5/24/2006 12:00:24 AM
        /// 
        /// End Enumeration.
        /// 
        /// </code>
        /// </remarks>
        public UserMessages EnumUserMsg(string gamerTag)
        {
            UserMessages userMsgs = new UserMessages();
            
            if (_MsgToolProcess.Run(String.Format("/enumusermsg /usertag:{0}",gamerTag)) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
            String[] output=_MsgToolProcess.Output.Split('\n');
            if (output[1] == "There were no messages in this user's message queue.")
            {
                return userMsgs;
            }
            int idx = 3;
            while (idx < output.Length && output[idx].Trim() != "")
            {
                userMsgs.Add(new UserMessage(output[idx]));
                idx++;
            }
            return userMsgs;
        }

        // MSGTOOL /deleteusermsg /id:[id] [ /user:[puid] | /usertag:[tag] ]
        /// <summary>
        /// Deletes a user message using the Message ID and PUID.
        /// </summary>
        /// <param name="MsgId">Message ID returned from EnumMessage function</param>
        /// <param name="puid">User's PUID</param>
        /// <remarks>This command line generated the following output: msgtool /deleteusermsg /id:2 /user:2533274801615275
        /// <code>
        /// Checking user information ...
        /// Successfully deleted message ID 2 from the queue of user 2533274801615275
        /// 
        /// </code>
        /// </remarks>
        public void DeleteUserMsg(uint MsgId, ulong puid)
        {
            string args = String.Format("/deleteusermsg /id:{0} /user:{1}", MsgId, puid);
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }

        /// <summary>
        /// Deletes a user message using the Message ID and GamerTag
        /// </summary>
        /// <param name="MsgId">Message ID returned from EnumMessage function</param>
        /// <param name="gamerTag">User's GamerTag</param>
        /// <remarks>This command line generated the following output: msgtool /deleteusermsg /id:2 /usertag:coerwyn
        /// <code>
        /// Checking user information ...
        /// Successfully deleted message ID 2 from the queue of user 2533274801615275
        /// 
        /// </code>
        /// </remarks>
        public void DeleteUserMsg(uint MsgId, string gamerTag)
        {
            string args = String.Format("/deleteusermsg /id:{0} /usertag:{1}", MsgId, gamerTag);
            if (_MsgToolProcess.Run(args) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }

        /// <summary>
        /// Allows running MsgTool with custom argument string.
        /// Mainly used for negative testing.
        /// </summary>
        /// <param name="arguments">Argument string to be used when calling MsgTool.</param>
        public void RunMsgTool(string arguments)
        {
            if (_MsgToolProcess.Run(arguments) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }

        /// <summary>
        /// Runs MsgTool taking an XML file of messages and recipients.
        /// </summary>
        /// <param name="XMLFile">XML File path</param>
        public void XMLMessage(string XMLFile)
        {
            _MsgToolProcess.ExecutionTimeout = 6000;  // Boost timeout to 100 mins
            if (_MsgToolProcess.Run(String.Format(@"/addxmlmsg /xml:{0}", XMLFile)) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }

        /// <summary>
        /// Runs MsgTool taking an XML file of messages and recipients and *only* validates the XML format.
        /// </summary>
        /// <param name="XMLFile">XML File path</param>
        public void CheckXMLMessage(string XMLFile)
        {
            _MsgToolProcess.ExecutionTimeout = 6000;  // Boost timeout to 100 mins
            if (_MsgToolProcess.Run(String.Format(@"/addxmlmsg /xml:{0} /validatexml", XMLFile)) != 0)
            {
                throw new MsgToolException("MsgTool Failed.", _MsgToolProcess.Output);
            }
        }
    }

    /// <summary>
    /// Language Enum for the strings in MsgTool
    /// </summary>
    public enum StringLanguage
    {
    english=1,
    japanese,
    german,
    french,
    spanish,
    italian,
    korean,
    chinese,
    portuguese
    }

    /// <summary>
    /// Exception class for MsgTool runner
    /// </summary>
    public class MsgToolException : ProcessException
    {
        public MsgToolException() : base("MsgTool") {}
        public MsgToolException(string message) : base("MsgTool", message) {}
        public MsgToolException(string message, Exception innerException) : base("MsgTool", message, innerException) {}
        public MsgToolException(string message, string output) : base("MsgTool", message, output) {}
        public MsgToolException(string message, string output, Exception innerException) :
            base("MsgTool", message, output, innerException) {}
    }

    /// <summary>
    /// A Row returned from the Enum functions of MsgTool of what messages are sent.
    /// </summary>
    public class MessageEntry
    {
        // TitleID, MsgID, Sent, ExpireDate, Description
        public uint titleID;
        public uint msgID;
        public DateTime sentDate;
        public DateTime expireDate;
        public string description;

        /// <summary>
        /// Creates a new MsgTool Message line from a string that MsgTool returns.
        /// </summary>
        /// <param name="entry">Formatted String from MsgTool</param>
        /// <remarks>The tool returns each row like "TitleID, MsgID, Sent, ExpireDate, Description"</remarks>
        public MessageEntry(string entry)
        {
            string[] fields = entry.Split(',');
            if (fields.Length == 5)
            {
                titleID = Convert.ToUInt32(fields[0]);
                msgID = Convert.ToUInt32(fields[1]);
                sentDate = Convert.ToDateTime(fields[2]);
                expireDate = Convert.ToDateTime(fields[3]);
                description = fields[4];
            }
        }
        /// <summary>
        /// Tests if object is equal to this MessageEntry
        /// </summary>
        /// <param name="obj">Object to test</param>
        /// <returns>True if both objects are the same</returns>
        public override bool Equals(object obj)
        {
            if (obj is MessageEntry)
            {
                return
                    (
                    ((MessageEntry)obj).titleID == titleID &&
                    ((MessageEntry)obj).msgID == msgID &&
                    ((MessageEntry)obj).sentDate == sentDate &&
                    ((MessageEntry)obj).expireDate == expireDate &&
                    ((MessageEntry)obj).description == description 
                    );
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// Gets the hashcode for this instance
        /// </summary>
        /// <returns>Hashcode</returns>
        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

    }

    /// <summary>
    /// Collection of MessageEntry objects
    /// </summary>
    public class MessageEntries : CollectionBase
    {
        public MessageEntries() {}

        /// <summary>
        /// Indexer for MessageEntries
        /// </summary>
        public MessageEntry this[int index]
        {
            get { return List[index] as MessageEntry; }
            set { List[index] = value; }
        }

        /// <summary>
        /// Adds a MessageEntry to the collection
        /// </summary>
        /// <param name="val">MessageEntry to add</param>
        /// <returns>Index of MessageEntry</returns>
        public int Add(MessageEntry val)
        {
            return List.Add(val);
        }

        /// <summary>
        /// Tests if MessageEntry is in the collection
        /// </summary>
        /// <param name="val">MessageEntry to test</param>
        /// <returns>True if it is already in the collection</returns>
        public bool Contains(MessageEntry val)
        {
            return List.Contains(val);
        }

        /// <summary>
        /// Removes a MessageEntry from the collection
        /// </summary>
        /// <param name="val">MessageEntry to remove</param>
        public void Remove(MessageEntry val)
        {
            List.Remove(val);
        }
    }

    /// <summary>
    /// A Message for a particular User.  Returned in the collection from the EnumUserMsg function.
    /// </summary>
    public class UserMessage
    {
        // SenderID, SentTime, MessageID, MFlg, SenderTitleID, ExpireDate
        public uint senderID;
        public uint titleID;
        public uint msgID;
        public int MFlag;
        public DateTime sentDate;
        public DateTime expireDate;

        /// <summary>
        /// Creates a new MsgTool User Message line from a string that MsgTool enumUserMsg returns.
        /// </summary>
        /// <param name="entry">Formatted String from MsgTool</param>
        /// <remarks>The tool returns each row like "SenderID, SentTime, MessageID, MFlg, SenderTitleID, ExpireDate"</remarks>
        public UserMessage(string entry)
        {
            string[] fields = entry.Split(',');
            if (fields.Length == 6)
            {
                senderID = Convert.ToUInt32(fields[0]);
                sentDate = Convert.ToDateTime(fields[1]);
                msgID = Convert.ToUInt32(fields[2]);
                MFlag = Convert.ToInt32(fields[3]);
                titleID = Convert.ToUInt32(fields[4]);
                expireDate = Convert.ToDateTime(fields[5]);
                
            }
        }

        /// <summary>
        /// Determines if this UserMessage is equal to another object
        /// </summary>
        /// <param name="obj">Object to be tested</param>
        /// <returns>True if they are equal</returns>
        public override bool Equals(object obj)
        {
            if (obj is UserMessage)
            {
                return
                    (
                    ((UserMessage)obj).senderID == senderID &&
                    ((UserMessage)obj).sentDate == sentDate &&
                    ((UserMessage)obj).msgID == msgID &&
                    ((UserMessage)obj).MFlag == MFlag &&
                    ((UserMessage)obj).titleID == titleID &&
                    ((UserMessage)obj).expireDate == expireDate
                    );
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// Gets the hashcode for this object
        /// </summary>
        /// <returns>The hashcode</returns>
        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

    }

    /// <summary>
    /// Collection of UserMessage objects
    /// </summary>
    public class UserMessages : CollectionBase
    {
        public UserMessages() {}

        /// <summary>
        /// Indexer for UserMessage
        /// </summary>
        public UserMessage this[int index]
        {
            get { return List[index] as UserMessage; }
            set { List[index] = value; }
        }

        /// <summary>
        /// Adds a new UserMessage to the collection
        /// </summary>
        /// <param name="val">UserMessage to add</param>
        /// <returns>Index of message</returns>
        public int Add(UserMessage val)
        {
            return List.Add(val);
        }

        /// <summary>
        /// Tests if a UserMessage is already in the collection
        /// </summary>
        /// <param name="val">UserMessage to test</param>
        /// <returns>True if UserMessage is in the collection</returns>
        public bool Contains(UserMessage val)
        {
            return List.Contains(val);
        }

        /// <summary>
        /// Removes a UserMessage from the collection
        /// </summary>
        /// <param name="val">UserMessage to remove</param>
        public void Remove(UserMessage val)
        {
            List.Remove(val);
        }
    }
}
/* ------------------------------
 Microsoft Windows [Version 5.2.3790]
(C) Copyright 1985-2003 Microsoft Corp.

C:\Documents and Settings\a-johnk>path
PATH=C:\WINNT\system32;C:\WINNT;C:\WINNT\System32\Wbem;C:\Program Files\Microsoft ADS\bin;C:\Program Files\Microsoft ADS\tools;C:\
Program Files\Dell\SysMgt\oma\bin;C:\Program Files\Microsoft SQL Server\80\Tools\BINN;D:\webroot\xbltools

C:\Documents and Settings\a-johnk>dir
 Volume in drive C is Win2K
 Volume Serial Number is CC80-D514

 Directory of C:\Documents and Settings\a-johnk

05/12/2006  10:41 PM    <DIR>          .
05/12/2006  10:41 PM    <DIR>          ..
05/11/2006  10:13 PM    <DIR>          Desktop
05/11/2006  05:12 PM    <DIR>          Favorites
05/11/2006  09:48 PM    <DIR>          My Documents
08/11/2004  12:02 PM    <DIR>          Start Menu
08/11/2004  12:03 PM                 0 Sti_Trace.log
               1 File(s)              0 bytes
               6 Dir(s)   6,599,094,272 bytes free

C:\Documents and Settings\a-johnk>msgtool

Tool to add messages to the Xbox Live Messaging Service

Usage:
    MSGTOOL /addstring /id:<id> /text:<text> /lang:<language>
    MSGTOOL /addsystemmsg /id:<id> /expiration:<expiration> [/recommended]
    MSGTOOL /enumsysmsg
    MSGTOOL /addtitlemsg /id:<id> /title:<titleid> /expiration:<expiration> [/recommended]
    MSGTOOL /enumtitlemsg /title:<titleid>
    MSGTOOL /deletemsg /id:<id> /title:[<titleid | 0>]
    MSGTOOL /revokemsg /id:<id> /title:[<titleid | 0>]
    MSGTOOL /addusermsg /id:<id> [ /user:<puid> | /usertag:<tag> ] /expiration:<expiration> [/recommended]
    MSGTOOL /enumusermsg [ /user:<puid> | /usertag:<tag> ]
    MSGTOOL /deleteusermsg /id:<id> [ /user:<puid> | /usertag:<tag> ]

Definitions:
    <id>         - A numerical identifier for the string (in decimal)
    <user>       - Unique Xbox Live identifier for the desired user (in decimal)
    <usertag>    - Unique Xbox Live gamertag for the desired user
    <titleid>    - Unique Xbox Live identifier for the desired title (in decimal)
                   If title ID is in Hex notation, it must start with 0x (zero, then x)
                   Note: for /deletemsg or /revokemsg, use titleid 0 to delete system messages
    <language>   - Language of the given text string - 1=english
                                                       2=japanese
                                                       3=german
                                                       4=french
                                                       5=spanish
                                                       6=italian
                                                       7=korean
                                                       8=chinese
                                                       9=portuguese
    <text>       - Text for the message
    <expiration> - Date and time when the message will expire - Example: "10/31/2002"
                   Remember that dates for Live are in the UTC time zone (+8 from PST).
    recommended  - Specifies that the message is a recommended message. By default, messages
                   are marked as required.
                   Note: The Xbox 360 simply shows both recommended and required messages
                   in the message center. There is no enforced viewing of messages sent by
                   this tool. Special messages (such as voice bans) are sent through the
                   CUST front door that performs extra work to force the Xbox 360 to read
                   them. Recommended and required messages are still honored by the Xbox 1
                   dashboard

Description:
    Adding a message is a two step process. Typically, the message you are sending will
    be of a type that we commonly send, so you can skip the first step and simply use the known
    string ID in the second step.

    First, you need to add the message string to the string service in all required languages
    using the msgtool /addstring syntax.

    Second, you need to associate the string ID with the appropriate queue (system, title
    or user) using the msgtool /addXXXmsg syntax.

Examples:
    Adding a string for English:
    msgtool /addstring /id:50000 /text:"Message" /lang:1

    Adding a system message which uses the above string, expiring two days from now:
    msgtool /addsystemmsg /id:50000 /expiration:"5/17/2006"

    Adding a system-title message for users of title 1431502860:
    msgtool /addtitlemsg /id:50000 /title:1431502860 /expiration:"5/17/2006"

    Adding a system-title message for same title above, using Hex notation (Note the 0x):
    msgtool /addtitlemsg /id:50000 /title:0x5553000C /expiration:"5/17/2006"

    Adding a Recommended User message using user's PUID :
    msgtool /addusermsg /id:50000 /user:27517529866 /expiration:"5/17/2006" /recommended

    Adding a Required User message using user's Gamertag (Note: it's /usertag, not /user):
    msgtool /addusermsg /id:50000 /usertag:CreativeGamertag /expiration:"5/17/2006"

    Enumerating a User's messages using user's Gamertag:
    msgtool /enumusermsg /usertag:CreativeGamertag

    Enumerating title messages:
    msgtool /enumtitlemsg /title:0x5553000C

    Enumerating system messages:
    msgtool /enumsysmsg

    Deleting a title message:
    msgtool /deletemsg /id:<msgid> /title:0x5553000C

    Revoking a system message:
    msgtool /revokemsg /id:<msgid> /title:0

        Note: 'deleting' a system message means deleting it from the system message
        table so it will no longer be delivered to users when they sign in.
        'revoking' a system message means deleting it from the system message
        table so it will no longer be delivered to users when they sign in AND
        deleting all instances of it from user message table that have already
        been delivered.

    Deleting a message from a User's message queue:
    --> Do an /enumusermsg first, then use the msgid you get in the call below
    msgtool /deleteusermsg /user:27517529866  /id:<msgid>


C:\Documents and Settings\a-johnk>msgtool /addstring /id:50000 /text:"This is a test." /lang:1
Adding string - id:50000,lang:1,text:This is a test.
String Service address 10.20.1.5:11020
String Service address 10.20.1.5:11020


String added successfully.

C:\Documents and Settings\a-johnk>msgtool /addstring /id:50001 /text:"This is a test." /lang:1
Adding string - id:50001,lang:1,text:This is a test.
String Service address 10.20.1.5:11020
String Service address 10.20.1.5:11020


String added successfully.

C:\Documents and Settings\a-johnk>msgtool /enumsysmsg

Enumerating System Messages...
There were no messages in the system message queue.

C:\Documents and Settings\a-johnk>msgtool /addsystemmsg /id:50001 /expiration:"5/17/2006"
Checking for existence of string 50001...
Adding system message - id:50001,expiration:5/17/2006
System message added successfully.

C:\Documents and Settings\a-johnk>msgtool /enumsysmsg

Enumerating System Messages...

TitleID, MsgID, Sent, ExpireDate, Description
0, 1074107393, 5/16/2006 10:45:58 PM, 5/16/2006 11:59:58 PM, Xbox Live

End Enumeration.


C:\Documents and Settings\a-johnk>msgtool /revokemsg /id:50001 /title:0
System or title message was successfully deleted or revoked.

C:\Documents and Settings\a-johnk>msgtool /enumsysmsg

Enumerating System Messages...

TitleID, MsgID, Sent, ExpireDate, Description
0, 1074107393, 5/16/2006 10:45:58 PM, 5/16/2006 11:59:58 PM, Xbox Live

End Enumeration.


C:\Documents and Settings\a-johnk>msgtool /revokemsg /id:1074107393 /title:0
System or title message was successfully deleted or revoked.

C:\Documents and Settings\a-johnk>msgtool /enumsysmsg

Enumerating System Messages...
There were no messages in the system message queue.

C:\Documents and Settings\a-johnk>msgtool /enumtitlemsg /title:0

Error: An error occurred while attempting to use the TitleID supplied.
       Please check format and try again.

Exception text is: Invalid title id '0'

C:\Documents and Settings\a-johnk>msgtool /addtitlemsg /id:50001 /title:0xFFFE07D0 /expiration:"5/20/2006"
Checking for existence of string 50001...
Adding title message - title:0xFFFE07D0,id:50001,expiration:5/20/2006
Title message added successfully.

C:\Documents and Settings\a-johnk>msgtool /enumtitlemsg /title:0xFFFE07D0

Enumerating Messages for Title: 4294838224 ...

TitleID, MsgID, Sent, ExpireDate, Description
4294838224, 1074107394, 5/19/2006 4:21:07 PM, 5/20/2006 12:00:07 AM, Xbox Live

End Enumeration.


C:\Documents and Settings\a-johnk>msgtool /enumtitlemsg /title:0xFFFE07D1

Enumerating Messages for Title: 4294838225 ...
There were no messages in the system message queue.

C:\Documents and Settings\a-johnk>msgtool /addusermsg /id:50001 /usertag:coerwyn /expiration:"5/20/2006"
Checking user information ...
Checking for existence of string 50001...
Adding user message - user:2533274801615275,id:50001,expiration:5/20/2006
User message added successfully.

C:\Documents and Settings\a-johnk>msgtool /enumusermsg /usertag:coerwyn
Checking user information ...

SenderID, SentTime, MessageID, MFlg, SenderTitleID, ExpireDate
0, 5/19/2006 8:11:05 PM, 1, 1, 4294836224, 5/20/2006 12:00:05 AM

End Enumeration.


C:\Documents and Settings\a-johnk>
 */

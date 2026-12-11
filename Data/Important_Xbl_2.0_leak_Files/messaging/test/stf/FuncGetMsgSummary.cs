using System;
using ServerTestFramework;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tets for GetMessageSummary
    /// </summary>
    /// Positive cases check for success hr. Because this message is used to validate the
    ///   exhaustive set of Send cases this list is short.  Summary contents will be checked
    ///   against expected.
    /// Negative Casescheck for failure hr that makes sense and is consistent.
    [TestGroup]
        public void FuncGetMsgSummary()
    {
        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged Non Exportable" )]
        public void Flagged_NonExportable()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "DataCenter Port (no SPI Data)" )]
        public void NoSpiData_DCPort()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "User Not Logged On" )]
        public void User_NotAlive()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Check X-Delay" )]
        public void XDelayCheck()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Wrong URL, Notification" )]
        public void Url_Notification()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Wrong URL, Presence" )]
        public void Url_Presence()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Wrong URL, Messaging" )]
        public void Url_Messaging()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Wrong UA version" )]
        public void UserAgent_WrongVersion()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "User Doesn't Exist" )]
        public void User_DoesNotExist()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "User PUID zero" )]
        public void User_Zero()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Message ID zero" )]
        public void MessageId_Zero()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Message ID invalid" )]
        public void MessageId_Invalid()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged Non Exportable, Datacenter Port" )]
        public void Flagged_NonExportable_DCPort()
        {
        }
    }
}

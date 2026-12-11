using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Collections;
using System.Data;
using System.Data.SqlClient;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.Stats.StatsDBSim;
using ServerTestFramework.LiveService.Stats.Util;
using xonline.common.config;
using ServerTestFramework.LiveService.Presence;
using xonline.common.service;


namespace ServerTestFramework.LiveService.Stats
{
    /// <summary>
    ///  This class encapsulate the communication between the  test client and the stats FD
    /// </summary>
    public class StatsFD
    {
        public string ServiceName;
        protected int ServiceId =(int)XOService.Stats;
//		
        protected IPEndPoint statsVI =Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd);

        protected FDTransaction xAct = new FDTransaction();  ///object to post data to Stats FD.
        // protected Memstats;  /// object to memory stats simulator.

        public StatsFD()
        {
            //
            // TODO: Add constructor logic here
            //
        }



        public byte[]	GenerateHttpHeader(IPEndPoint Serverip, MemoryStream reqStream,BundledAuthData authData)
        {
            //			if (CrapHeader!=null)				return CrapHeader;
            StringBuilder sbURL;

            sbURL = new StringBuilder();
            sbURL.Append( "POST " );
            sbURL.Append( ServiceName);

            if(authData!=null)
                sbURL.Append( " HTTP/1.1\r\n" );
            else
                sbURL.Append( " HTTP/1.0\r\n" );

            //sbURL.Append( "Expect: 100-continue\r\n");
            sbURL.Append( "Relja: true\r\n");  // This header was requested by SLamb to differentiate tools/tests and real clients
            sbURL.Append( "Connection: Keep-Alive\r\n");
            sbURL.Append( "Host: "+statsVI.Address.ToString()+"\r\n");


            sbURL.Append( "Content-Type: xon/" + ((int)ServiceId).ToString("x")+"\r\n");
            sbURL.Append( "User-Agent: "+((int)ServiceId).ToString("x")+"/0.10.4715\r\n");

            if(authData!=null)
                sbURL.Append(BundledAuthData.HTTP_HEADER_BUNDLED_AUTH_DATA+":"+authData.GetBase64EncodedString()+"\r\n");




            sbURL.Append( "Content-Length: " +  reqStream.Length+"\r\n\r\n");

            System.Text.ASCIIEncoding	AE=new System.Text.ASCIIEncoding();

            byte []CrapHeader=AE.GetBytes(sbURL.ToString());
            return CrapHeader;
        }


        //public Execute()
        /// this function executes the test case and verifyes.
        protected void  PopulateSlot(StatReqBase req,ref CSGInfo Slot)
        {

            Slot.machinePuid = 0x0009FFFFFFFFFFFF;
            Slot.titleId= req.TitleID;
            Slot.titleVersion=1;

            if(!req.IsArbitrated)
            {
                Slot.userPuid0= (req.Users.Length>=1)?req.Users[0]:0;
                Slot.userPuid1=(req.Users.Length>=2)?req.Users[1]:0;
                Slot.userPuid2=(req.Users.Length>=3)?req.Users[2]:0;
                Slot.userPuid3=(req.Users.Length>=4)?req.Users[3]:0;
            }



        }


        // this function posts stats to actual stats FD
        public byte[] PostTOStatsFD(StatReqBase req,ref uint Xerr)
        {
            uint delay=0;
            return PostTOStatsFD(req,ref Xerr,ref delay);
        }

        public byte[] PostTOStatsFD(StatReqBase req,ref uint Xerr,ref uint xdelay)
        {
            Xerr=0;
            MemoryStream reqStream = new MemoryStream( 512 );
            req.GetWireData().WriteStream(reqStream);

            ServiceName = req.GetServiceName();
            byte[]	httpHeader;

            FDTransaction xAct = new FDTransaction();


            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            PopulateSlot(req, ref slot);

            // We don't use CSGInfo.ClientType directly, as we don't want to add an additional dependancy
            // on it to code which uses PostTOStatsFD() and StatsPostReq
            switch (req.PlatformBit)
            {
                case PlatformBit.Xenon:
                    slot.SetClientType(CSGInfo.ClientType.Xenon);
                    break;
                case PlatformBit.PC:
                    slot.SetClientType(CSGInfo.ClientType.PC);
                    break;
                default:
                    throw new ArgumentException("Did not recognize the Request's Platform Bit!", "req.PlatformBit");
            }

            if(req.IsArbitrated)
            {
                xAct.endPoint = Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd_int);
                httpHeader=GenerateHttpHeader(statsVI,reqStream,req.authData);
                xAct.Execute(httpHeader, reqStream,ref slot,false);

            }
            else
            {
                xAct.endPoint = Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd);
                httpHeader=GenerateHttpHeader(statsVI,reqStream,null);
                
                xAct.Execute(httpHeader, reqStream,ref slot,true);

            }


            if( (xAct.XErr != 0) )
            {
                Xerr = xAct.XErr;
            }

            xdelay =xAct.XDelay;


            return xAct.ResponseContents;


        }
        // this function posts  stats to im memory Db

    }

    public  class BaseManager:StatsFD
    {
        public StatsIMDB  Im_Stats  = new StatsIMDB();
        public bool IsAttributeEqual(ref XrlSubAttr t1, ref XrlSubAttr t2, ref string expString)
        {
            if(t1.Info.ID != t2.Info.ID)
            {
                //	throw new StatsException(707,"verify: GetUnitStats invalid AttrID Expected : "+t1.Info.ID+" Received :-"+t2.Info.ID);
                expString="verify: GetUnitStats invalid AttrID Expected : "+t1.Info.ID+" Received :-"+t2.Info.ID;
                return false;
            }
            if(t1.Info.Type != t2.Info.Type)
            {
                //throw new StatsException(707,"verify: GetUnitStats invalid AttrTpye Expected : "+t1.Info.Type+" Received :-"+t2.Info.Type);
                expString="verify: GetUnitStats invalid AttrTpye Expected : "+t1.Info.Type+" Received :-"+t2.Info.Type;
                return false;
            }


            switch (t1.Info.Type)
            {
                case (byte)XrlAttrType.Long:
                    if(((XrlAttrUInt)t1.Data).Data!=((XrlAttrUInt)t2.Data).Data)
                    {
                        //	throw new StatsException(707,"verify: GetUnitStats invalid Data Expected : "+((XrlAttrUInt)t1.Data).Data+" Received :-"+((XrlAttrUInt)t2.Data).Data);
                        expString=	"verify: GetUnitStats invalid Data Expected : "+((XrlAttrUInt)t1.Data).Data+" Received :-"+((XrlAttrUInt)t2.Data).Data;
                        return false;
                    }
                    break;
                case (byte)XrlAttrType.LongLong:
                    if(((XrlAttrULong)t1.Data).Data!=((XrlAttrULong)t2.Data).Data)
                    {
                        //throw new StatsException(707,"verify: GetUnitStats invalid Data Expected : "+((XrlAttrULong)t1.Data).Data+" Received :-"+((XrlAttrULong)t2.Data).Data);
                        expString="verify: GetUnitStats invalid Data Expected : "+((XrlAttrULong)t1.Data).Data+" Received :-"+((XrlAttrULong)t2.Data).Data;
                        return false;
                    }
                    break;
                case (byte)XrlAttrType.Double:
                    if(((XrlAttrDouble)t1.Data).Data!=((XrlAttrDouble)t2.Data).Data)
                    {
                        //throw new StatsException(707,"verify: GetUnitStats invalid Data Expected : "+((XrlAttrDouble)t1.Data).Data+" Received :-"+((XrlAttrDouble)t2.Data).Data);
                        expString= "verify: GetUnitStats invalid Data Expected : "+((XrlAttrDouble)t1.Data).Data+" Received :-"+((XrlAttrDouble)t2.Data).Data;
                        return false;
                    }

                    break;
                case (byte)XrlAttrType.String:
                    if(t1.Info.ID == 4)
                    {
                        if(((XrlAttrString)t1.Data).Data!=((XrlAttrString)t2.Data).Data)
                        {
                            //throw new StatsException(707,"verify: GetUnitStats invalid Data Expected : "+((XrlAttrString)t1.Data).Data+" Received :-"+((XrlAttrString)t2.Data).Data);
                            expString= "verify: GetUnitStats invalid Data Expected : "+((XrlAttrString)t1.Data).Data+" Received :-"+((XrlAttrString)t2.Data).Data;
                            return false;
                        }
                    }
                    else
                    {
                        if(((XrlAttrUTFString)t1.Data).Data!=((XrlAttrUTFString)t2.Data).Data)
                        {
                            //	throw new StatsException(707,"verify: GetUnitStats invalid Data Expected : "+((XrlAttrUTFString)t1.Data).Data+" Received :-"+((XrlAttrUTFString)t2.Data).Data);
                            expString= "verify: GetUnitStats invalid Data Expected : "+((XrlAttrUTFString)t1.Data).Data+" Received :-"+((XrlAttrUTFString)t2.Data).Data;
                            return false;
                        }
                    }

                    break;
            }
            return true;
        }

        public virtual  uint PostTOStatsIMDB(StatsPostReq req)
        {
            Im_Stats.ClearQueue();
            Im_Stats.QueueStatsPost(req);
            uint [] errors=Im_Stats.ExecuteAll();
            return errors[0];

        }
        public virtual  uint PostTOStatsIMDB(XRLSetRequest req)
        {
            Im_Stats.ClearQueue();
            Im_Stats.QueueStatsSet(req);
            uint [] errors=Im_Stats.ExecuteSetAll();
            return errors[0];

        }

        //Verify();
    }

    public class VerifyFlags
    {
        public static int Unit=1;
        public static int Player=2;
        public static int Teams=4;
        public static int Unit_Player=3;
        public static int Unit_Team=5;
        public static int Player_Team=6;
        public static int Unit_Team_Player=7;
        public static int Unit_VerifyGetOnly=8;
    }

    public class TestCaseException : Exception
    {

        public TestCaseException(string message) : base(message)
        {

        }
    }

    public class g_Statobj
    {
        public static TestManager TManager = new TestManager();
    }


    public  class MultiThreadedTestManager :BaseManager
    {
        public uint [] XErr;
        protected StatsPostReq[] requests;
        protected XRLSetRequest[] Setrequests;
        protected int intStartIndex;
        protected int Count;


        override public uint PostTOStatsIMDB(StatsPostReq req)
        {
            //

             Im_Stats.QueueStatsPost(req);
            return 1;

        }

        override public uint PostTOStatsIMDB(XRLSetRequest req)
        {
            //

            Im_Stats.QueueStatsSet(req);
            return 1;

        }
        public MultiThreadedTestManager(StatsIMDB Imdb ,XRLSetRequest[] req ,int Start,int count)
        {
            Im_Stats=Imdb;
            Setrequests =req;
            intStartIndex =Start;
            Count =count;
            XErr = new uint[Count];
        }


        public MultiThreadedTestManager(StatsIMDB Imdb ,StatsPostReq[] req ,int Start,int count)
        {
            Im_Stats=Imdb;
            requests =req;
            intStartIndex =Start;
            Count =count;
            XErr = new uint[Count];
        }
        public void ThreadProc()
        {
            byte[] PostResp= null;

            int eCount=0;
            for( int i=intStartIndex;i<(intStartIndex+Count);i++,eCount++)
            {
                //System.Console.WriteLine("index"+i);
                PostTOStatsIMDB(requests[i]);
                PostResp =PostTOStatsFD(requests[i],ref XErr[eCount]);
                if(XErr[eCount]!=0)
                    System.Console.WriteLine(XErr[eCount]);
            }

            // build PostResponse from



        }

        public void SetThreadProc()
        {

            for( int i=intStartIndex;i<(intStartIndex+Count);i++)
            {
                //System.Console.WriteLine("index"+i);
                PostTOStatsIMDB(Setrequests[i]);
                XRLSetResponse resp = (XRLSetResponse)Setrequests[i].Execute();
                if(resp.xResult!=0)
                 System.Console.WriteLine(resp.xResult);
            }

        }
    }
    /// <summary>
    /// Summary description for TestManager.
    /// </summary>

    public  class TestManager :BaseManager
    {
        public TestManager(){}

        public void ExecuteInMultipleThreadsAndVerify(XRLSetRequest[] req,int reqperthread)
        {
            int TotalNoOFthreads =req.Length%reqperthread==0?(req.Length/reqperthread):(req.Length/reqperthread+1);
            Thread[] TaskThreads= new Thread[TotalNoOFthreads];

            int RequestperThread= reqperthread;

            // create threads...
            // cleare Queue..
            Im_Stats.ClearQueue();
            int startindex=0;
            for(int i=0;i<TotalNoOFthreads;i++)
            {
                MultiThreadedTestManager temp = new MultiThreadedTestManager(Im_Stats,req,startindex,RequestperThread);
                startindex = startindex+RequestperThread;
                TaskThreads[i]=ThreadMaker.CreateThread(temp.SetThreadProc);
                TaskThreads[i].Start();
            }

            //wait till all threads are done.;
            for(int i=0;i<TotalNoOFthreads;i++)
            {
                TaskThreads[i].Join();
            }

            // execute all queued request in the inmemory DB.
            uint [] errors=Im_Stats.ExecuteSetAll();

            VerifyEnumPlayers(req[0].titleId,false);

        }

        public void ExecuteAndVerify(XRLSetRequest[] req,bool verify)
        {
            //bool verify=true;
            //bool verifyAttachment=false;

            for ( int i=0;i< req.Length;i++)
            {
                uint HResultIM =PostTOStatsIMDB(req[i]);
                XRLSetResponse resp = req[i].Execute();

                if(resp.xResult != HResultIM)
                    throw new TestCaseException("Invalid HR Server:"+resp.xResult+" Expected :"+HResultIM);



            }


            if(verify ==true)
                VerifyEnumPlayers(req[0].titleId,false);

        }

        public void ExecuteAndVerify(XRLResetUser req,uint xerror,bool verify)
        {


            XRLResponse resp = req.Execute();
            if(resp.xResult != xerror)
                throw new TestCaseException("Invalid HR Server:"+resp.xResult+" Expected :"+xerror);

            if(resp.xResult!=HResult.S_OK)
                return ;
            Im_Stats.PlayerDb.ResetUser(req.titleId,req.LBType,req.userPuid);


            if(verify ==true)
                VerifyEnumPlayers(req.titleId,false);

        }

        public void ExecuteAndVerify(StatsPostReq[] req,int VerifyFlag)
        {
            ExecuteAndVerify(req,VerifyFlag,true,false);
        }
        public void ExecuteAndVerify(StatsPostReq[] req,int VerifyFlag,bool VerifyOnEveryPost)
        {
            ExecuteAndVerify(req,VerifyFlag,VerifyOnEveryPost,false);
        }

        public void ExecuteInMultipleThreadsAndVerify(StatsPostReq[] req,int VerifyFlag,int reqperThread)
        {
            int TotalNoOFthreads =req.Length%reqperThread==0?(req.Length/reqperThread):(req.Length/reqperThread+1);
            Thread[] TaskThreads= new Thread[TotalNoOFthreads];

            int RequestperThread= req.Length/TotalNoOFthreads;

            // create threads...
            // cleare Queue..
            Im_Stats.ClearQueue();
            int startindex=0;
            for(int i=0;i<TotalNoOFthreads;i++)
            {
                MultiThreadedTestManager temp = new MultiThreadedTestManager(Im_Stats,req,startindex,RequestperThread);
                startindex = startindex+RequestperThread;
                TaskThreads[i]=ThreadMaker.CreateThread(temp.ThreadProc);
                TaskThreads[i].Start();
            }

            //wait till all threads are done.;
            for(int i=0;i<TotalNoOFthreads;i++)
            {
                TaskThreads[i].Join();
            }

            // execute all queued request in the inmemory DB.
            uint [] errors=Im_Stats.ExecuteAll();

            if((VerifyFlag & VerifyFlags.Player)==VerifyFlags.Player)
            {

                VerifyEnumPlayers(req[0].data.TitleID,false);

            }


        }
        public void HandleAttachment(byte[] response, uint titleid)
        {
            XRLSetResponse SetResp = (XRLSetResponse)new XRLSetResponse().ReadBytes(XResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT,response);


            for( int i=0;i<SetResp.SetRef.Length;i++)
            {
                bool found= false;
                PlayerTeamLb lb = (PlayerTeamLb) Im_Stats.PlayerDb._playerLbs[new TitleLbKey(titleid, SetResp.SetRef[i].LeaderBoardId)];
                if(lb==null)
                    throw new StatsException(HResult.XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD,"Invalid Title : "+titleid);

                lb.Rerank();
                for( int j=0;j<lb._rankedEntries.Count;j++)
                {
                    if(j>10)
                    {
                        throw new StatsException(707,"ERROR :Usere should not be qualified"+SetResp.SetRef[i].UserPuid);
                    }
                    PlayerTeamLbEntry  PalyerEntry=(PlayerTeamLbEntry)	lb._rankedEntries[j];
                    if(PalyerEntry._ulUserId==SetResp.SetRef[i].UserPuid)
                    {
                        PalyerEntry._AttachmentPath = SetResp.Token.PathName;
                        found=true;
                    }
                }
                if(!found)
                    throw new StatsException(707,"ERROR :Usere should not be qualified"+SetResp.SetRef[i].UserPuid);

            }
            XRLCommitAttachment req= new XRLCommitAttachment(titleid,50,50,SetResp.Token.PathNameLen,SetResp.Token.PathName,SetResp.SetRefLen,SetResp.SetRef);
            XRLResponse commitResp = req.Execute();

            if(commitResp.xResult!=0)
                throw new StatsException(commitResp.xResult,"ERROR :Commit failed");

        }


        public void ExecuteAndVerify(StatsPostReq[] req,int VerifyFlag,bool VerifyOnEveryPost,bool Attachments)
        {
            bool verify=true;
            bool verifyAttachment=false;

            for ( int i=0;i< req.Length;i++)
            {
                byte[] PostResp= null;
                uint HResultFD=0;
                uint HResultIM =PostTOStatsIMDB(req[i]); //TODO: Edit to make expected value be THE expected value... no special cases after this runs.
                PostResp =PostTOStatsFD(req[i],ref HResultFD);

                // build PostResponse from

                // Arb returns immediately with S_OK
                if(req[i].IsArbitrated == true &&  HResultIM == HResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT)
                {
                    Global.RO.Warn("Ignoring CAN_UPLOAD_ATTACHMENT for Arbitrated request");
                }
                else if(!Attachments && HResultFD != HResultIM)
                    throw new TestCaseException("Invalid HR Server:"+HResultFD+" Expected :"+HResultIM);

                if(Attachments && req[i].IsXenon)
                {
                    if(HResultFD !=0 && PostResp.Length !=0)
                        throw new Exception("StatsPost should not send any response even if user qulafies for Att  for 360 title");
                }
                else if(Attachments && HResultFD !=0 )
                {
                    
                    if(Attachments && HResultFD == HResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT)
                    {
                        HandleAttachment(PostResp,req[i].data.TitleID);
                        verifyAttachment= true;
                        continue;
                    }
                    else
                    {
                        throw new TestCaseException("Invalid HR Server:"+HResultFD+" Expected :"+HResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT);
                    }
                   
                }

                // TODO: Make this fail in the multiple call scenario
                // Negative Testcase
                else if(HResultFD !=0 && HResultFD == HResultIM)
                {
                    System.Console.WriteLine("Error Verified Hresult :"+HResultFD);
                    verify= false; // This means even calls that succeeded won't be verified! // No verification: automatic pass  o.o
                    continue;
                }


            }

            // TODO: Move 360 Verifcation code from ReplaceUserStats into common code... just check IsXenon Flag... :D
            if(verify)
            {
                if((VerifyFlag & VerifyFlags.Player)==VerifyFlags.Player)
                {

                    VerifyEnumPlayers(req[0].data.TitleID,verifyAttachment);

                }
            }




        }

        // Also the negative test case?  o.O  -- Requires that that LB be completely empty :O
        public void ExecuteAndVerifyBadReq(StatsPostReq[] req,uint XError,LeaderboardInfo[] PlayerLBs)
        {
            for ( int i=0;i< req.Length;i++)
            {
                uint HResultFD=0;
                PostTOStatsFD(req[i],ref HResultFD);

                if(HResultFD != XError)
                    throw new TestCaseException("Invalid HR Server:" + HResultFD + " Expected :" + XError);


            }

            // verify that LB is empty
            if(PlayerLBs!=null && PlayerLBs.Length>0)
            {
                for(int idx=0;idx<PlayerLBs.Length;idx++)
                {
                    IsPlayerLbEmpty(req[0].data.TitleID,PlayerLBs[idx]._uiLbId,PlayerLBs[idx]._ServerIndex);
                }

            }


        }

        public void IsPlayerLbEmpty(uint title, uint LBID,int Serverindex)
        {
            XRLGetRequest _req = new XRLGetRequest(1);
            _req.AddGetData(title,0,LBID);
            XRLGetResponse _resp=_req.Execute();

            XrlAttrUInt LBSize  = (XrlAttrUInt) _resp.RespData[0].AttList.SubAttr[0].Data;

            if(LBSize !=null && LBSize.Data!=0)
                throw new StatsException(707,"LB "+LBID+"Should be empty but has "+LBSize.Data+"records");
        }
        
        public bool CompareEnumUserEntry(EnumLBUserdata user,PlayerTeamLbEntry player,ref string Excepstring,bool Attachment)
        {

            if(user.Userdata.UserID != player._ulUserId)
            {
                Excepstring = "verify: EnumUserStats Invalid USer expected u1: "+player._ulUserId+" Received :"+user.Userdata.UserID;
                return false;
            }

            if(user.Userdata.Rating != (ulong)player._lRating)
            {
                Excepstring = "verify: EnumUserStats Rating expected u1: "+player._lRating+" Received :"+user.Userdata.Rating;
                return false;
            }

            for(int i=0;i<user.AttList.SubAttr.Length;i++)
            {
                XrlSubAttr tmp= user.AttList.SubAttr[i];
                XrlSubAttr tparam= (XrlSubAttr)player._stats[(short)tmp.Info.ID];

                if(tparam ==null)
                {
                    if(tmp.Info.ID== SpecialAttrib.AttachmentPathName)
                    {
                        string pathnme= Encoding.UTF8.GetString(player._AttachmentPath);
                        XrlAttrUTFString tempStr= (XrlAttrUTFString)tmp.Data;
                        if(pathnme !=  tempStr.Data)
                        {
                            Excepstring = "verify: EnumUserStats invalid pathname  ";
                            return false;
                        }
                        else
                            return true;

                    }
                    else if(tmp.Info.Type ==(byte)XrlAttrType.None && tmp.Data==null)
                    {
                        return true;
                    }
                    else
                    {
                        Excepstring = "verify: EnumUserStats invalid Attribute : "+tmp.Info.ID;
                        return false;
                    }
                }

                if(!IsAttributeEqual(ref tparam,ref tmp,ref Excepstring))
                    return false;



            }




            return true;
        }

        public void VerifyEnumPlayers(uint title, bool attachment)
        {
            foreach(TitleLbKey  tlbkey in Im_Stats.PlayerDb._playerLbs.Keys)
            {
                PlayerTeamLb lb = (PlayerTeamLb) Im_Stats.PlayerDb._playerLbs[tlbkey];
                if(lb._uiTitleId==title)
                {
                    // get the first user and create attrib list
                    PlayerTeamLbEntry tmp = null;
                    if (lb._rankedEntries.Count > 1)
                    {
                        tmp = (PlayerTeamLbEntry)lb._rankedEntries[0];
                    }
                    else
                    {
                        if (lb._lbEntries.Keys.Count > 1)
                        {
                            IEnumerator keyEnum = lb._lbEntries.Keys.GetEnumerator();
                            keyEnum.MoveNext(); // Move to the first entry in the collection

                            tmp = (PlayerTeamLbEntry)lb._lbEntries[ (ulong) keyEnum.Current ];
                        }
                    }

                    if (tmp == null)
                    {
                        tmp = new PlayerTeamLbEntry(1);
                    }

                    ArrayList temp = new ArrayList();
                    foreach(short Statid in tmp._stats.Keys)
                    {
                        temp.Add((ushort)Statid);
                    }

                    if (attachment)
                    {
                        temp.Add((ushort)SpecialAttrib.AttachmentPathName);
                    }

                    ushort[] attribs = (ushort[]) temp.ToArray(typeof(ushort));

                    ArrayList enumlist = lb.GetRankedList();

                    ulong totalEntries = (ulong)lb._rankedEntries.Count;
                    if(totalEntries == 0)
                    {
                        XRLEnumLBRequest _req = new XRLEnumLBRequest(lb._uiTitleId, lb._uiLbId, 1, 0, 50, attribs);
                        XRLEnumLBResponse _resp = _req.ExecuteEx();
                        if (_resp.RepUserLBLen != 0)
                        {
                            throw new StatsException(707, "verify: EnumUserStats Expected Record count: " + totalEntries + " Received: " + _resp.RepUserLBLen);
                        }
                    }

                    ulong mindex           = 0;
                    int   CurrUUidx        = 0;
                    int   TotalEntriesSeen = 0;

                    uint entriesPerRequest = 50;
                    for ( ulong Start = 0 ; Start < totalEntries ; Start += entriesPerRequest )
                    {
                        XRLEnumLBRequest _req = new XRLEnumLBRequest(lb._uiTitleId, lb._uiLbId, (Start + 1), 0, entriesPerRequest, attribs);
                        XRLEnumLBResponse _resp = _req.ExecuteEx();

                        ulong ExpectedEntries = totalEntries - Start;
                        if (ExpectedEntries > entriesPerRequest)
                        {
                            ExpectedEntries = entriesPerRequest;
                        }

                        //Global.RO.Warn("st:"+Start+"totalEntries"+totalEntries);

                        // Give up if we didn't get the expected number of entries back
                        if ( ExpectedEntries != _resp.RepUserLBLen )
                        {
                            throw new StatsException(707, "verify: EnumUserStats Expected Record count: " + ExpectedEntries + " Received: " + _resp.RepUserLBLen);
                        }

                        // TODO: erh, wha?
                        //code under construction

                        RankedList rlist = (RankedList)enumlist[CurrUUidx];
                        for( ulong idx = 0 ; idx < ExpectedEntries ; idx++, mindex++ )
                        {
                            // Get the next "page" if we've walked off the edge of the previous one.

                         // if ( idxRList >= (ulong)rlist._Entries.Count )
                            if ( mindex >= (ulong)TotalEntriesSeen + (ulong)rlist._Entries.Count )
                            {
                                TotalEntriesSeen += rlist._Entries.Count;

                                // mindex will never be greater than the totalEntries... so we'll never hit this when there's nothing to find
                                rlist = (RankedList)enumlist[ ++CurrUUidx ];
                            }

                            EnumLBUserdata Udata = _resp.RepUserLB[idx];

                            // Verify the "page" we are looking at contains the requested entry
                         // if ( idxRList >= (ulong)rlist._Entries.Count ) // seems like this should never ever ever be false, the first if should catch it.
                            if ( mindex >= (ulong)TotalEntriesSeen && mindex < (ulong)TotalEntriesSeen + (ulong)rlist._Entries.Count)
                            {
                                string msg = "";
                                bool found = false;

                                // If both are ranked lists, they should exactly parallel eachother right?
                                for (int idy = 0; idy < rlist._Entries.Count; idy++)
                                {
                                    if (CompareEnumUserEntry(Udata, (PlayerTeamLbEntry)rlist._Entries[idy], ref msg, attachment))
                                    {
                                        found = true;
                                        break;
                                    }
                                }

                                if (!found)
                                {
                                    // If we didn't find one of the entries, msg will contain the last error reported (all others get glossed over)
                                    throw new StatsException(707, msg);
                                }
                            }
                            else
                            {
                                throw new StatsException(707, "verify: EnumUserStats Invalid user: " + Udata.Userdata.UserID);
                            }
                        }
                    }
                }

                //XRLEnumLBRequest _req = new XRLEnumLBRequesttitleid,lbtype,0,0,10,1,

            }
        }

        public void VerifyGetPlayers(XRLGetRequest  req)
        {
            VerifyGetPlayers(req, HResult.S_OK);
        }
        public void VerifyGetPlayers(XRLGetRequest  req, uint ExpectedError)
        {
            XRLGetResponse resp = req.Execute();
            VerifyGetPlayersRsp(req, resp, ExpectedError);
        }

        public void VerifyGetPlayersRsp(XRLGetRequest  req,XRLGetResponse  resp, uint ExpectedError)
        {
            

            if(resp.xResult != HResult.S_OK)
            {
                if(resp.xResult !=ExpectedError)
                    throw new StatsException(resp.xResult,"Unexpected HR : "+resp.xResult);
                else
                    return;
            }

            if(req.ReqData.Length != resp.RespData.Length)
                throw new StatsException(707,"Expected Record count is "+req.ReqData.Length+" But Received "+resp.RespData.Length);

            for( int i=0; i<req.ReqData.Length;i++)
            {
                GetRequestData data = req.ReqData[i];
                GetResponseData rpsdata = resp.RespData[i];
                // make sure that correct recode is availaible

                if(data.m_dwLeaderBoardType != rpsdata.Resphead.dwLeaderBoardType)
                    throw new StatsException(707,"Expected LB Type is "+data.m_dwLeaderBoardType+" But Received "+rpsdata.Resphead.dwLeaderBoardType);
                if(data.m_qwUserId != rpsdata.Resphead.userPuid)
                    throw new StatsException(707,"Expected User is "+data.m_qwUserId+" But Received "+rpsdata.Resphead.userPuid);
                if(data.AttribId.Length != rpsdata.AttList.SubAttr.Length)
                    throw new StatsException(707,"Expected Attrib Count is "+data.AttribId.Length+" But Received "+rpsdata.AttList.SubAttr.Length);

                TitleLbKey tlbkey = new TitleLbKey(data.m_dwTitleId,data.m_dwLeaderBoardType);
                PlayerTeamLb lb = (PlayerTeamLb) Im_Stats.PlayerDb._playerLbs[tlbkey];

                if(lb ==null)
                {
                    XrlSubAttr[] SubAttr =rpsdata.AttList.SubAttr;
                    for(int attidx=0;attidx<SubAttr.Length;attidx++)
                    {
                        if((int)SubAttr[attidx].Info.Type != (int)XrlAttrType.None)
                            throw new StatsException(707,"Invalid Type Expected None");
                        if( SubAttr[attidx].Data != null)
                            throw new StatsException(707,"Invalid data Expected null");
                    }
                    return ;
                }

                if(lb._lbEntries.Contains(data.m_qwUserId))
                {
                    PlayerTeamLbEntry  PalyerEntry=(PlayerTeamLbEntry)lb._lbEntries[data.m_qwUserId];
                    XrlSubAttr[] SubAttr =rpsdata.AttList.SubAttr;
                    for(int attidx=0;attidx<SubAttr.Length;attidx++)
                    {
                        if(SubAttr[attidx].Info.ID == SpecialAttrib.AttachmentPathName)
                        {
                            if((int)SubAttr[attidx].Info.Type != (int)XrlAttrType.String)
                                throw new StatsException(707,"Invalid Type Expected string");
                            XrlAttrUTFString tmp  = (XrlAttrUTFString)SubAttr[attidx].Data;
                            string pathnme= Encoding.UTF8.GetString(PalyerEntry._AttachmentPath);
                            if(	tmp.Data != pathnme)
                                throw new StatsException(707,"Invalid Attachemnt  Expected "+pathnme+" Received "+tmp.Data);
                        }
                        if(SubAttr[attidx].Info.ID == SpecialAttrib.AttachmentSize)
                        {
                            if((int)SubAttr[attidx].Info.Type != (int)XrlAttrType.Long)
                                throw new StatsException(707,"Invalid Type Expected int");
                            XrlAttrUInt tmp = (XrlAttrUInt) SubAttr[attidx].Data;
                            if(tmp.Data!=PalyerEntry._AttachmentSize)
                                throw new StatsException(707,"Invalid Attachemnt size  Expected "+PalyerEntry._AttachmentSize+" Received "+tmp.Data);
                        }
                        else if (SubAttr[attidx].Info.ID == SpecialAttrib.Rating)
                        {
                            if((int)SubAttr[attidx].Info.Type != (int)XrlAttrType.LongLong)
                                throw new StatsException(707,"Invalid Type Expected long");
                            XrlAttrULong tmp =(XrlAttrULong) SubAttr[attidx].Data;
                            if(tmp.Data!=(ulong)PalyerEntry._lRating)
                                throw new StatsException(707,"Invalid rating  Expected "+PalyerEntry._lRating+" Received "+tmp.Data);

                        }
                        else if (SubAttr[attidx].Info.ID == SpecialAttrib.Rank)
                        {
                            if((int)SubAttr[attidx].Info.Type != (int)XrlAttrType.LongLong)
                                throw new StatsException(707,"Invalid Type Expected long");
                            XrlAttrULong tmp =(XrlAttrULong) SubAttr[attidx].Data;
                            if(tmp.Data!=PalyerEntry._uiRank)
                                throw new StatsException(707,"Invalid rank  Expected "+PalyerEntry._uiRank+" Received "+tmp.Data);

                        }
                        else if (SubAttr[attidx].Info.ID == SpecialAttrib.Nickname)
                        {
                            if((int)SubAttr[attidx].Info.Type != (int)XrlAttrType.String)
                                throw new StatsException(707,"Invalid Type Expected string");
                            XrlAttrString  tmp =(XrlAttrString) SubAttr[attidx].Data;
                            if(tmp.Data!=PalyerEntry._NickName)
                                throw new StatsException(707,"Invalid nickname  Expected "+PalyerEntry._NickName+" Received "+tmp.Data);

                        }
                        else if (SubAttr[attidx].Info.ID == SpecialAttrib.LeaderboardSize)
                        {
                            if((int)SubAttr[attidx].Info.Type != (int)XrlAttrType.Long)
                                throw new StatsException(707,"Invalid Type Expected int");
                            XrlAttrUInt tmp =(XrlAttrUInt) SubAttr[attidx].Data;
                            if(tmp.Data!=lb._lbEntries.Count)
                                throw new StatsException(707,"Invalid LB Size  Expected "+lb._lbEntries.Count+" Received "+tmp.Data);

                        }
                        else if(PalyerEntry._stats.Contains((short)SubAttr[attidx].Info.ID))
                        {
                            XrlSubAttr PlayerAttr  = (XrlSubAttr)PalyerEntry._stats[(short)SubAttr[attidx].Info.ID];
                            string error= null;
                            if(!IsAttributeEqual(ref PlayerAttr,ref SubAttr[attidx],ref error))
                                throw new StatsException(707,error);

                        }
                        else
                        {
                            if((int)SubAttr[attidx].Info.Type != (int)XrlAttrType.None)
                                throw new StatsException(707,"Invalid Type Expected None");
                            if( SubAttr[attidx].Data != null)
                                throw new StatsException(707,"Invalid data Expected null");
                        }


                        }

                }
                else
                {
                    // user does not exist make sure that ALL attributes are NULL.

                }

            }

        }

        public XRLEnumLBResponse ExecuteAndVerifyEnumPlayers(XRLEnumLBRequest _req, uint Expectedentries)
        {
                XRLEnumLBResponse _resp=_req.ExecuteEx();
                if(Expectedentries !=_resp.RepUserLBLen)
                    throw new StatsException(707,"verify: EnumUserStats Expected Record count: "+Expectedentries+" Received :"+_resp.RepUserLBLen);

                TitleLbKey  tlbkey = new TitleLbKey(_req.TitleId,_req.LBType);
                PlayerTeamLb lb = (PlayerTeamLb) Im_Stats.PlayerDb._playerLbs[tlbkey];

                if(lb == null)
                {// LEaderboard is empty.
                    if(_resp.RepUserLBLen!=0)
                        throw new StatsException(707,"verify: EnumUserStats Expected Record count: 0 Received :"+_resp.RepUserLBLen);

                }
                lb.Rerank();
                ArrayList enumlist = lb.GetRankedList();
                int TotalSize = lb._rankedEntries.Count;
                // Find correct entries to compare.
                int CurrUUidx =0;
                if( _req.IsPivotUser==1)
                {
                    //find the user.
                    int idx=0;
                    int totalAbove=0;
                    bool found=false;
                    for(;idx<enumlist.Count && !found;idx++)
                    {
                        RankedList  rlist=(RankedList)	enumlist[idx];
                        int ridx=0;
                        for(;ridx<rlist._Entries.Count;ridx++)
                        {
                            PlayerTeamLbEntry player =(PlayerTeamLbEntry)rlist._Entries[ridx];
                            if(player._ulUserId==_req.Pivot)
                            {
                                found=true;
                                totalAbove = ridx;
                                break;
                            }
                        }

                    }
                    if(found)
                    {

                        for(int ydx=idx-2;ydx>=0;ydx--)
                        {
                            totalAbove +=((RankedList)enumlist[ydx])._Entries.Count;
                            
                            if(totalAbove >= _req.PageSize/2)
                            {
                                if((TotalSize-ydx)< _req.PageSize) 
                                {
                                    int tmpidx = (int)(ydx-(int)(_req.PageSize-(TotalSize-ydx)));
                                    if(tmpidx>totalAbove)
                                        CurrUUidx=tmpidx;
                                }
                                else
                                    CurrUUidx=ydx;
                                break;
                            }
                        }
                    }
                    else
                    {
                        //user not fond error
                        if(_resp.RepUserLBLen!=0)
                            throw new StatsException(707,"verify: EnumUserStats Expected Record count: 0 Received :"+_resp.RepUserLBLen);

                    }
                }
                else
                {
                    // find the rank entry.
                    int rank=0;
                    for(int idx=0;idx<enumlist.Count;idx++)
                    {
                        rank +=((RankedList)enumlist[idx])._Entries.Count;
                        if((ulong)rank>=_req.Pivot)
                        {
                            CurrUUidx=idx;
                            break;
                        }
                    }
                }


                for(ulong idx=0;idx<Expectedentries;idx++)
                {
                    EnumLBUserdata Udata=_resp.RepUserLB[idx];
                    RankedList  rlist=(RankedList)	enumlist[CurrUUidx];
                    if(Udata.Userdata.Rating<(ulong)rlist.Rating)
                    {
                        CurrUUidx++;
                        rlist=(RankedList)	enumlist[CurrUUidx];
                    }

                    if(Udata.Userdata.Rating==(ulong)rlist.Rating)
                    {
                        bool found=false;
                        string msg="";
                        for (int idy=0;idy<rlist._Entries.Count;idy++)
                        {

                            if(CompareEnumUserEntry(Udata,(PlayerTeamLbEntry)rlist._Entries[idy],ref msg,false))
                            {
                                found=true;
                                break;
                            }
                        }
                        if(!found)
                            throw new StatsException(707,msg);

                    }
                    else
                        throw new StatsException(707,"wrong user "  );
                }
                return _resp;

                //XRLEnumLBRequest _req = new XRLEnumLBRequesttitleid,lbtype,0,0,10,1,

            }
    }






}

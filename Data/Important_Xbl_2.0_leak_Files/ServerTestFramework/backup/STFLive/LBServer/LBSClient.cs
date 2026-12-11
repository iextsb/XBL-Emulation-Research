using System;
using System.Net;
using System.IO;
using System.Collections;
using System.Net.Sockets;
using ServerTestFramework;
using ServerTestFramework.LiveService;


namespace ServerTestFramework.LiveService.LBServer
{
    /// <summary>
    /// Summary description for LBSClient.
    /// </summary>
    public class LBSClient
    {
        protected TcpClient client=null;
        public int ReciveTimeOut= 35000;
        public int SendTimeOut=35000;
        public string Name;
        public int ClientID=0;
        System.Net.Sockets.NetworkStream outStream=null;

        public LBSClient(string name)
        {
            Name=name;
        }

        public void Connect(IPEndPoint endPoint)
        {
            if (null != client)
            {
                client.Close();
            }

            client = new TcpClient();
            client.ReceiveTimeout = ReciveTimeOut;
            client.SendTimeout    = SendTimeOut;

            try
            {
                client.Connect(endPoint);
                
            }
            catch(Exception e)
            {
                Console.WriteLine(e.Message);
                throw e;
            }

            try
            {
                // send LBSHellomessage
                outStream=client.GetStream();
                ReqHello hello= new ReqHello(Name);
                byte[] req= (byte[])hello;
                outStream.Write(req,0,req.Length);

                byte []responseData=new byte[client.ReceiveBufferSize];
                outStream.Read(responseData,0,responseData.Length);

                RepHello resp =(RepHello)new RepHello().ReadBytes(responseData);

                if(resp.hdr.wMsgType ==msgTypes.RepHello)
                    ClientID=resp.dwCid;
                else
                {
                    throw new Exception("Invalid Response from server expected RepHello recived #:"+resp.hdr.wMsgType.ToString());

                }
            }
            catch(Exception e)
            {
                Console.WriteLine(e.Message);

                DisConnect();

                throw new Exception(e.Message, e);
            }
        }

        public void DisConnect()
        {
            if (outStream != null)
            {
                outStream.Close();
                outStream = null;
            }

            if (client != null)
            {
                client.Close();
                client = null;
            }
        }

        public ArrayList Execute(LBSRequest Req, int reqid)
        {
            ArrayList Resps = new ArrayList();

            if (outStream != null)
            {
                //send a beginrequest message
                short ProcCount = (short)Req.ProcCalls.Count;

                BeginRequest breq = new BeginRequest(ProcCount, reqid);
                byte[] req0 = (byte[])breq;
                outStream.Write(req0, 0, req0.Length);

                //send all calls to LBServer.
                foreach (ProcCall proc in Req.ProcCalls)
                {
                    byte[] req = (byte[])proc;
                    outStream.Write(req, 0, req.Length);
                }
                // read the Response and build the ProcResp.

                BinaryReader reader = new BinaryReader(outStream);
                while (true)
                {
                    ProcCallResp tmp = (ProcCallResp)new ProcCallResp().ReadStream(reader);
                    if (tmp == null)
                        break;
                    else
                        Resps.Add(tmp);

                }
            }
            else
            {
                throw new Exception("call connect before calling Execute");
            }
            

            return Resps;
        }
    }
}

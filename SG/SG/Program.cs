using System.Net;
using System.Net.Sockets;

namespace SG
{
    class Program
    {
        /*
        struct KerbUser
        {
            public byte[] Header;
            public byte[] DhData;
            public byte[] ApData;
            public byte[] Addr;
            public byte[] Authenticator;
            public byte[] Time;
            public byte[] Usec;
        }
        */

        struct KerbUser
        {
            public byte[] Address;

            public byte[] ApRequest;
            public byte[] Authenticator;

            public byte[] Usec;
            public byte[] AuthTime;
        }

        static byte[] ApKey = { 0x6D, 0xC2, 0xA6, 0x05, 0xDA, 0x32, 0x1F, 0x19, 0x02, 0x67, 0x79, 0x24, 0x1A, 0x27, 0x0C, 0x2B };

        static byte[] StaticKey = { 0x01, 0x6E, 0xE5, 0x2C, 0xF8, 0x4A, 0x96, 0x97, 0xB3, 0x6E, 0x2C, 0x2F, 0x80, 0x15, 0x1A, 0xA0 };
        static byte[] StaticIv = { 0x8A, 0xED, 0xCC, 0xA6, 0x6F, 0x76, 0x88, 0x6F, 0xD0, 0x3F, 0xF6, 0x25, 0xBB, 0x6B, 0xC3, 0x13 };

        static UdpClient Server;

        static int PacketCount = 1;

        static void Handle(IPEndPoint EndPoint, byte[] Request)
        {
            int RequestLength = Request.Length;

            byte[] Temp = new byte[2];
            Buffer.BlockCopy(Request, 4, Temp, 0, 2);
            Array.Reverse(Temp, 0, 2);
            UInt16 Type = BitConverter.ToUInt16(Temp, 0);
            UInt16 HeaderSize = BitConverter.ToUInt16(Request, 6);

            //Console.WriteLine(Type.ToString("X"));
            //Console.WriteLine(HeaderSize.ToString("X"));

            int DataOffset = 0;
            int DataLength = 0;

            KerbUser User = new KerbUser();

            if (Type == 0x258 && HeaderSize == 0x18)
            {
                Console.WriteLine("KeyExXbToSg");

                User.Address = new byte[4];
                Buffer.BlockCopy(Request, 0xC, User.Address, 0, 4);

                for (int i = 0; i < RequestLength; i++)
                {
                    byte b1 = Request[i];
                    byte b2 = Request[i + 1];

                    if (b1 == 0x82 && b2 == 0x58)
                    {
                        DataOffset = i + 4;
                        DataLength = BitConverter.ToUInt16(Request, i + 2) - 4;

                        //Console.WriteLine(DataOffset.ToString("X"));
                        //Console.WriteLine(DataLength.ToString("X"));

                        User.ApRequest = new byte[DataLength];
                        Buffer.BlockCopy(Request, DataOffset, User.ApRequest, 0, DataLength);

                        break;
                    }
                }

                if (User.ApRequest == null)
                {
                    Console.WriteLine("[ERROR] Failed to find ApRequest!");
                    return;
                }

                int Count = 0;

                for (int i = 0; i < User.ApRequest.Length; i++)
                {
                    byte b1 = User.ApRequest[i];
                    byte b2 = User.ApRequest[i + 1];
                    byte b3 = User.ApRequest[i + 2];
                    byte b4 = User.ApRequest[i + 3];

                    if (b1 == 3 && b2 == 2 && b3 == 1 && b4 == 0x17)
                    {
                        Count++;
                    }

                    if (Count == 2)
                    {
                        DataOffset = i + 10;
                        DataLength = User.ApRequest[i + 9];

                        //Console.WriteLine(DataOffset.ToString("X"));
                        //Console.WriteLine(DataLength.ToString("X"));

                        User.Authenticator = new byte[DataLength];
                        Buffer.BlockCopy(User.ApRequest, DataOffset, User.Authenticator, 0, DataLength);
                        User.Authenticator = Tools.RC4HmacDecrypt(ApKey, User.Authenticator, User.Authenticator.Length, 0xB);

                        //for (int x = 0; x < User.Authenticator.Length; x++)
                        //{
                            //Console.Write(User.Authenticator[x].ToString("X2"));
                        //}
                        //Console.Write("\n");

                        User.Usec = new byte[3];
                        Buffer.BlockCopy(User.Authenticator, 0x6D, User.Usec, 0, 3);

                        User.AuthTime = new byte[0xF];
                        Buffer.BlockCopy(User.Authenticator, 0x74, User.AuthTime, 0, 0xF);

                        break;
                    }
                }

                if (User.Authenticator == null
                    || User.Usec == null
                    || User.AuthTime == null)
                {
                    Console.WriteLine("[ERROR] Failed to find Authenticator!");
                    return;
                }

                byte[] Data1 =
                {
                    0x0A, 0xDF, 0x72, 0x7C, 0x00, 0x9B, 0xD7, 0xD8, 0x38, 0xA5, 0x4B, 0x02,
                    0x00, 0x00, 0x00, 0xFA, 0x01, 0x00, 0x00, 0x00, 0x44, 0x03, 0x1A, 0x5F,
                    0xF6, 0x49, 0x78, 0x00, 0x14, 0x00, 0x00, 0x00
                };

                byte[] EncData1 = Tools.AESEncrypt(StaticKey, StaticIv, Data1);

                byte[] Data2 =
                {
                    0x7B, 0x3E, 0x30, 0x3C, 0xA0, 0x11, 0x18, 0x0F, 0x32, 0x30, 0x32, 0x34,
                    0x31, 0x31, 0x31, 0x33, 0x30, 0x34, 0x35, 0x36, 0x32, 0x35, 0x5A, 0xA1,
                    0x05, 0x02, 0x03, 0x0A, 0x06, 0x68, 0xA2, 0x20, 0x30, 0x1E, 0xA0, 0x04,
                    0x02, 0x02, 0xFF, 0x7D, 0xA1, 0x16, 0x04, 0x14, 0xFE, 0x61, 0xD8, 0xF1,
                    0x87, 0xA1, 0xF8, 0x6A, 0x63, 0x04, 0x47, 0x7E, 0xBE, 0x74, 0xA3, 0x43,
                    0x38, 0x62, 0x8B, 0x2B
                };

                Buffer.BlockCopy(User.AuthTime, 0, Data2, 8, 0xF);
                Buffer.BlockCopy(User.Usec, 0, Data2, 0x1B, 3);

                byte[] EncData2 = Tools.RC4HmacEncrypt(ApKey, Data2, Data2.Length, 0xC);

                byte[] Response = File.ReadAllBytes("bin/KeyExSgToXb.bin");

                Buffer.BlockCopy(User.Address, 0, Response, 0xC, 4);
                Buffer.BlockCopy(EncData1, 0, Response, 0x24, 0x20);
                Buffer.BlockCopy(EncData2, 0, Response, 0xC7, 0x58);

                Server.Send(Response, EndPoint);
            }
            else
            {
                if (RequestLength == 0x20)
                {
                    Console.WriteLine("PulseXbToSg");

                    byte[] Data1 =
                    {
                        0x09, 0x53, 0x08, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
                        0x00, 0x00, 0x00, 0x00
                    };
                    byte[] EncData1 = Tools.AESEncrypt(StaticKey, StaticIv, Data1);

                    byte[] Response =
                    {
                        0x10, 0xF7, 0x13, 0x00, 0xC0, 0x1C, 0xD0, 0xB8, 0xF8, 0xDE, 0xF5, 0xDE,
                        0xB5, 0x36, 0x5D, 0x20, 0x1E, 0x50, 0x11, 0x33, 0x01, 0x00, 0x79, 0x86,
                        0x9B, 0x8F, 0x21, 0x29, 0x5D, 0x33, 0x96, 0xAC
                    };

                    Buffer.BlockCopy(EncData1, 0, Response, 4, 0x10);

                    Server.Send(Response, EndPoint);
                }

                if (RequestLength == 0x24)
                {
                    Console.WriteLine("1");

                    byte[] Data1 =
                    {
                        0x02, 0x04, 0x05, 0xB4, 0x00, 0x19, 0x5A, 0xA1, 0xE8, 0x50, 0xEB, 0x34,
                        0x38, 0xE6, 0x9C, 0xED
                    };
                    byte[] EncData1 = Tools.AESEncrypt(StaticKey, StaticIv, Data1);

                    byte[] Response =
                    {
                        0x93, 0xF7, 0x13, 0x00, 0x8E, 0xBB, 0x0B, 0xEB, 0x5F, 0xD1, 0x03, 0x48,
                        0x70, 0xD2, 0xDD, 0x1E, 0xC4, 0x93, 0xA9, 0xC0, 0x60, 0x12, 0xFC, 0xFE,
                        0x02, 0x00, 0x11, 0x84, 0x0C, 0x4E, 0xB1, 0x29, 0xC6, 0x99, 0x4F, 0x2C
                    };

                    Buffer.BlockCopy(EncData1, 0, Response, 4, 0x10);

                    Server.Send(Response, EndPoint);

                    int a = 1;

                    while (a <= 10)
                    {
                        byte[] Http1 = File.ReadAllBytes(string.Format("bin/http_data/{0}.bin", a.ToString()));

                        Server.Send(Http1, EndPoint);

                        Thread.Sleep(100);

                        a++;
                    }
                }
            }
        }

        static void Listen()
        {
            Server = new UdpClient(new IPEndPoint(IPAddress.Any, 3074));

            while (true)
            {
                if (Server.Available > 0)
                {
                    IPEndPoint EndPoint = new IPEndPoint(0, 0);

                    byte[] Request = Server.Receive(ref EndPoint);

                    new Thread(new ThreadStart(() => Handle(EndPoint, Request))).Start();
                }

                Thread.Sleep(100);
            }
        }

        static void Main(string[] args)
        {
            Console.Title = "SG";

            new Thread(new ThreadStart(() => Listen())).Start();

            while (true) { }
        }
    }
}

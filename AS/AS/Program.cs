using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace AS
{
    class Program
    {
        struct KerbUser
        {
            public byte[] Timestamp;
            public byte[] Authenticator;
            public byte[] Principal;
            public byte[] AuthTime;
        }

        static byte[] SessionKey = { 0x1D, 0x51, 0x34, 0x08, 0x9A, 0x03, 0xEA, 0xE8, 0x2B, 0x8A, 0x15, 0x98, 0xC9, 0x41, 0xA8, 0x7B };
        static byte[] KdcNonceHmacKey = { 0xB8, 0x3B, 0xDF, 0xBB, 0xCE, 0x00, 0xBB, 0xC3, 0x66, 0x73, 0x21, 0xAA, 0x69, 0x7C, 0x3E, 0x65 };
        static byte[] XemacsLogonKey = { 0x98, 0x68, 0x46, 0xCC, 0xFF, 0x49, 0x25, 0xAB, 0x91, 0x7F, 0x07, 0x6C, 0x62, 0xF3, 0x49, 0x49 };
        static byte[] TgsKey1 = { 0x02, 0x35, 0x5A, 0xA7, 0x08, 0x30, 0x90, 0x60, 0xCB, 0x8B, 0x97, 0xC7, 0xA4, 0xE8, 0xA5, 0xF0 };
        static byte[] TgsKey2 = { 0x32, 0x35, 0xFE, 0x1B, 0x3B, 0x9B, 0xDE, 0xC6, 0xD3, 0x7D, 0xFE, 0x5E, 0xCC, 0x65, 0x3B, 0xAD };
        static byte[] SGIP = { 0xC0, 0xA8, 0x00, 0xCB }; 

        static UdpClient Server;

        static void Handle(IPEndPoint EndPoint, byte[] Request)
        {
            Console.WriteLine(EndPoint.ToString());

            int RequestLength = Request.Length;
            int Id = RequestLength >> 4;

            //Console.WriteLine(Id.ToString("X"));

            int DataOffset = 0;
            int DataLength = 0;

            KerbUser User = new KerbUser();

            // XEMACS
            if (Id == 0x49)
            {
                Console.WriteLine("XEMACS");

                for (int i = 0; i < RequestLength - 8; i++)
                {
                    byte b1 = Request[i];
                    byte b2 = Request[i + 1];
                    byte b3 = Request[i + 2];
                    byte b4 = Request[i + 3];

                    if (b1 == 3 && b2 == 2 && b3 == 1 && b4 == 0x17)
                    {
                        DataOffset = i + 8;
                        DataLength = Request[i + 7];

                        User.Timestamp = new byte[DataLength];
                        Buffer.BlockCopy(Request, DataOffset, User.Timestamp, 0, DataLength);
                        User.Timestamp = Tools.RC4HmacDecrypt(SessionKey, User.Timestamp, User.Timestamp.Length, 1);

                        User.AuthTime = new byte[0xF];
                        Buffer.BlockCopy(User.Timestamp, 6, User.AuthTime, 0, 0xF);

                        Console.WriteLine(Encoding.ASCII.GetString(User.AuthTime));
                    }

                    if (b1 == 'X' && b2 == 'E' && b3 == '.')
                    {
                        DataOffset = i + 3;
                        DataLength = 0xC;

                        User.Principal = new byte[0xC];
                        Buffer.BlockCopy(Request, DataOffset, User.Principal, 0, DataLength);

                        Console.WriteLine(Encoding.ASCII.GetString(User.Principal) + "\n");

                        break;
                    }
                }

                if (User.AuthTime == null || User.Principal == null)
                {
                    //Console.WriteLine("[ERROR] [XEMACS] Failed to get auth time and principal!");
                    return;
                }

                byte[] Data1 = File.ReadAllBytes("bin/XEMACS_DATA_1.bin");

                Buffer.BlockCopy(User.Principal, 0, Data1, 0xB, 0xC);

                byte[] EncData1 = Tools.RC4HmacEncrypt(KdcNonceHmacKey, Data1, Data1.Length, 0x4B3);

                byte[] Data2 = File.ReadAllBytes("bin/XEMACS_DATA_2.bin");

                Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x32, 0xF);
                Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x56, 0xF);
                Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x69, 0xF);
                Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x7C, 0xF);

                byte[] EncData2 = Tools.RC4HmacEncrypt(SessionKey, Data2, Data2.Length, 8);

                byte[] Rep = File.ReadAllBytes("bin/XEMACS_REP.bin");

                Buffer.BlockCopy(EncData1, 0, Rep, 0x35, 0x6C);
                Buffer.BlockCopy(EncData2, 0, Rep, 0x219, 0xD8);

                Server.Send(Rep, EndPoint);
            }

            // XEAS 1
            if (Id == 0x16)
            {
                Console.WriteLine("XEAS 1");

                for (int i = 0; i < RequestLength - 8; i++)
                {
                    byte b1 = Request[i];
                    byte b2 = Request[i + 1];
                    byte b3 = Request[i + 2];
                    byte b4 = Request[i + 3];

                    if (b1 == 3 && b2 == 2 && b3 == 1 && b4 == 0x17)
                    {
                        DataOffset = i + 8;
                        DataLength = Request[i + 7];

                        User.Timestamp = new byte[DataLength];
                        Buffer.BlockCopy(Request, DataOffset, User.Timestamp, 0, DataLength);
                        User.Timestamp = Tools.RC4HmacDecrypt(XemacsLogonKey, User.Timestamp, User.Timestamp.Length, 1);

                        User.AuthTime = new byte[0xF];
                        Buffer.BlockCopy(User.Timestamp, 6, User.AuthTime, 0, 0xF);

                        Console.WriteLine(Encoding.ASCII.GetString(User.AuthTime));
                    }

                    if (b1 == 'X' && b2 == 'E' && b3 == '.')
                    {
                        DataOffset = i + 3;
                        DataLength = 0xC;

                        User.Principal = new byte[0xC];
                        Buffer.BlockCopy(Request, DataOffset, User.Principal, 0, DataLength);

                        Console.WriteLine(Encoding.ASCII.GetString(User.Principal) + "\n");

                        break;
                    }
                }

                if (User.AuthTime == null || User.Principal == null)
                {
                    //Console.WriteLine("[ERROR] [XEAS 1] Failed to get auth time and principal!");
                    return;
                }

                byte[] Rep = File.ReadAllBytes("bin/XEAS1_REP.bin");

                Buffer.BlockCopy(User.AuthTime, 0, Rep, 0x12, 0xF);

                Server.Send(Rep, EndPoint);
            }

            // XEAS 2
            if (Id == 0x18)
            {
                Console.WriteLine("XEAS 2");

                for (int i = 0; i < RequestLength - 8; i++)
                {
                    byte b1 = Request[i];
                    byte b2 = Request[i + 1];
                    byte b3 = Request[i + 2];
                    byte b4 = Request[i + 3];

                    if (b1 == 3 && b2 == 2 && b3 == 1 && b4 == 0x17)
                    {
                        DataOffset = i + 8;
                        DataLength = Request[i + 7];

                        User.Timestamp = new byte[DataLength];
                        Buffer.BlockCopy(Request, DataOffset, User.Timestamp, 0, DataLength);
                        User.Timestamp = Tools.RC4HmacDecrypt(XemacsLogonKey, User.Timestamp, User.Timestamp.Length, 1);

                        User.AuthTime = new byte[0xF];
                        Buffer.BlockCopy(User.Timestamp, 6, User.AuthTime, 0, 0xF);

                        Console.WriteLine(Encoding.ASCII.GetString(User.AuthTime));
                    }

                    if (b1 == 'X' && b2 == 'E' && b3 == '.')
                    {
                        DataOffset = i + 3;
                        DataLength = 0xC;

                        User.Principal = new byte[0xC];
                        Buffer.BlockCopy(Request, DataOffset, User.Principal, 0, DataLength);

                        Console.WriteLine(Encoding.ASCII.GetString(User.Principal) + "\n");

                        break;
                    }
                }

                if (User.AuthTime == null || User.Principal == null)
                {
                    //Console.WriteLine("[ERROR] [XEAS 2] Failed to get auth time and principal!");
                    return;
                }

                byte[] Data1 = File.ReadAllBytes("bin/XEAS2_DATA_1.bin");

                byte[] Data2 = File.ReadAllBytes("bin/XEAS2_DATA_2.bin");

                Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x32, 0xF);
                Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x56, 0xF);
                Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x69, 0xF);

                byte[] EncData2 = Tools.RC4HmacEncrypt(XemacsLogonKey, Data2, Data2.Length, 8);

                byte[] Rep = File.ReadAllBytes("bin/XEAS2_REP.bin");

                Buffer.BlockCopy(User.Principal, 0, Rep, 0x34, 0xC);

                Buffer.BlockCopy(Data1, 0, Rep, 0xA8, 0x159);

                Buffer.BlockCopy(EncData2, 0, Rep, 0x217, 0xD2);

                Server.Send(Rep, EndPoint);
            }

            // XETGS
            if (Id == 0x40)
            {
                int Type = 0;

                for (int i = 0; i < RequestLength - 1; i++)
                {
                    byte b1 = Request[i];
                    byte b2 = Request[i + 1];

                    if (b1 == 's' && b2 == 'g')
                    {
                        byte b3 = Request[i + 5];

                        if (b3 == '0')
                        {
                            Type = 1;
                            break;
                        }

                        if (b3 == '2')
                        {
                            Type = 2;
                            break;
                        }
                    }
                }

                if (Type == 1)
                {
                    Console.WriteLine("XETGS 1");

                    int Count = 0;

                    for (int i = 0; i < RequestLength - 8; i++)
                    {
                        byte b1 = Request[i];
                        byte b2 = Request[i + 1];
                        byte b3 = Request[i + 2];
                        byte b4 = Request[i + 3];

                        if (b1 == 3 && b2 == 2 && b3 == 1 && b4 == 0x17)
                        {
                            Count++;
                        }

                        if (Count == 3)
                        {
                            DataOffset = i + 10;
                            DataLength = Request[i + 9];

                            User.Authenticator = new byte[DataLength];
                            Buffer.BlockCopy(Request, DataOffset, User.Authenticator, 0, DataLength);
                            User.Authenticator = Tools.RC4HmacDecrypt(TgsKey1, User.Authenticator, User.Authenticator.Length, 7);

                            User.Principal = new byte[0xC];
                            Buffer.BlockCopy(User.Authenticator, 0x2D, User.Principal, 0, 0xC);

                            User.AuthTime = new byte[0xF];
                            Buffer.BlockCopy(User.Authenticator, 0x6F, User.AuthTime, 0, 0xF);

                            Console.WriteLine(Encoding.ASCII.GetString(User.AuthTime));
                            Console.WriteLine(Encoding.ASCII.GetString(User.Principal) + "\n");

                            break;
                        }
                    }

                    if (User.AuthTime == null || User.Principal == null)
                    {
                        //Console.WriteLine("[ERROR] [XETGS 1] Failed to get auth time and principal!");
                        return;
                    }

                    byte[] Data1 = File.ReadAllBytes("bin/XETGS1_DATA_1.bin");

                    Buffer.BlockCopy(SGIP, 0, Data1, 0x24, 4);

                    byte[] EncData1 = Tools.RC4HmacEncrypt(TgsKey2, Data1, Data1.Length, 0x4B2);

                    byte[] Data2 = File.ReadAllBytes("bin/XETGS1_DATA_2.bin");

                    Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x32, 0xF);
                    Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x56, 0xF);
                    Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x69, 0xF);
                    Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x7C, 0xF);

                    byte[] EncData2 = Tools.RC4HmacEncrypt(TgsKey1, Data2, Data2.Length, 8);

                    byte[] Rep = File.ReadAllBytes("bin/XETGS1_REP.bin");

                    Buffer.BlockCopy(EncData1, 0, Rep, 0x3A, 0xD0);
                    Buffer.BlockCopy(User.Principal, 0, Rep, 0x12C, 0xC);
                    Buffer.BlockCopy(EncData2, 0, Rep, 0x398, 0xC7);

                    Server.Send(Rep, EndPoint);
                }

                if (Type == 2)
                {
                    Console.WriteLine("XETGS 2");

                    int Count = 0;

                    for (int i = 0; i < RequestLength - 8; i++)
                    {
                        byte b1 = Request[i];
                        byte b2 = Request[i + 1];
                        byte b3 = Request[i + 2];
                        byte b4 = Request[i + 3];

                        if (b1 == 3 && b2 == 2 && b3 == 1 && b4 == 0x17)
                        {
                            Count++;
                        }

                        if (Count == 3)
                        {
                            DataOffset = i + 10;
                            DataLength = Request[i + 9];

                            User.Authenticator = new byte[DataLength];
                            Buffer.BlockCopy(Request, DataOffset, User.Authenticator, 0, DataLength);
                            User.Authenticator = Tools.RC4HmacDecrypt(TgsKey1, User.Authenticator, User.Authenticator.Length, 7);

                            User.Principal = new byte[0xC];
                            Buffer.BlockCopy(User.Authenticator, 0x2D, User.Principal, 0, 0xC);

                            User.AuthTime = new byte[0xF];
                            Buffer.BlockCopy(User.Authenticator, 0x6F, User.AuthTime, 0, 0xF);

                            Console.WriteLine(Encoding.ASCII.GetString(User.AuthTime));
                            Console.WriteLine(Encoding.ASCII.GetString(User.Principal) + "\n");

                            break;
                        }
                    }

                    if (User.AuthTime == null || User.Principal == null)
                    {
                        //Console.WriteLine("[ERROR] [XETGS 2] Failed to get auth time and principal!");
                        return;
                    }

                    byte[] Data1 = File.ReadAllBytes("bin/XETGS2_DATA_1.bin");

                    Buffer.BlockCopy(SGIP, 0, Data1, 0x24, 4);

                    byte[] EncData1 = Tools.RC4HmacEncrypt(TgsKey2, Data1, Data1.Length, 0x4B2);

                    byte[] Data2 = File.ReadAllBytes("bin/XETGS2_DATA_2.bin");

                    Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x32, 0xF);
                    Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x56, 0xF);
                    Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x69, 0xF);
                    Buffer.BlockCopy(User.AuthTime, 0, Data2, 0x7C, 0xF);

                    byte[] EncData2 = Tools.RC4HmacEncrypt(TgsKey1, Data2, Data2.Length, 8);

                    byte[] Rep = File.ReadAllBytes("bin/XETGS2_REP.bin");

                    Buffer.BlockCopy(EncData1, 0, Rep, 0x3A, 0xD0);
                    Buffer.BlockCopy(User.Principal, 0, Rep, 0x12C, 0xC);
                    Buffer.BlockCopy(EncData2, 0, Rep, 0x39B, 0xCA);

                    Server.Send(Rep, EndPoint);
                }
            }
        }

        static void Listen()
        {
            Server = new UdpClient(new IPEndPoint(IPAddress.Any, 88));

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
            Console.Title = "AS";

            new Thread(new ThreadStart(() => Listen())).Start();

            while (true) { }
        }
    }
}

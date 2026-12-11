#define _SECURE_SCL 0 //turn off vc2010 slowy junk

#include <winsock2.h>
#include <iostream>
#include <exception>
#include <string>
#include <fstream>
#include <array>
#include <sstream>
#include <algorithm>
#include <cctype>
#include <memory>

//Winsock lib
#pragma comment(lib, "ws2_32.lib")

// -- Wrap the ugly C stuff

class EpicFailException: public std::exception
{
public:
    EpicFailException(const std::string &exceptionMessage)
    {
        message=exceptionMessage;
    }

    const char* what() const
    {
        return message.c_str();
    }

private:
    std::string message;
};

//wrap a socket
class SuperTcpSocket
{
public:
    SuperTcpSocket()
    {
        sock=socket(AF_INET, SOCK_STREAM, IPPROTO_TCP);
    }

    SuperTcpSocket(SOCKET existingSocket)
    {
        sock=existingSocket;
    }

    ~SuperTcpSocket()
    {
        if (sock!=INVALID_SOCKET)
        {
            shutdown(sock, SD_BOTH);
            closesocket(sock);
            sock=INVALID_SOCKET;
        }
    }

    operator SOCKET()
    {
        return sock;
    }

    void Bind(int port)
    {
        sockaddr_in si;
        si.sin_family=AF_INET;
        si.sin_addr.s_addr=htonl(INADDR_ANY);
        si.sin_port=htons(port);
        int ret=bind(sock, (SOCKADDR*)&si, sizeof(si));
        if (ret)
        {
            std::stringstream message;
            message<<"Failed to bind on port "<<port<<".  bind() returned: "<<ret;
            throw EpicFailException(message.str());
        }
    }

    void Listen()
    {
        int ret=listen(sock, SOMAXCONN);
        if (ret)
        {
            std::stringstream message;
            message<<"Failed to listen.  listen() returned: "<<ret;
            throw EpicFailException(message.str());
        }
    }

    //returns true if something happened, false if timeout expired or error
    bool Select(bool read, bool write, bool error, int timeoutInMs)
    {
        fd_set readSet, writeSet, errorSet;
        FD_ZERO(&readSet);
        FD_ZERO(&writeSet);
        FD_ZERO(&errorSet);

        if (read)
            FD_SET(sock, &readSet);
        if (write)
            FD_SET(sock, &writeSet);
        if (error)
            FD_SET(sock, &errorSet);

        timeval time;
        time.tv_sec=timeoutInMs/1000;
        time.tv_usec=(timeoutInMs%1000)*1000;

        int ret=select(0, &readSet, &writeSet, &errorSet, &time);
        if (ret==0 || ret==SOCKET_ERROR)
            return false;
        return true;
    }

    //returns true if data was read, false on error or timeout
    bool ReceiveMore(std::stringstream &buffer, int timeoutInMs)
    {
        if (!Select(true, false, true, timeoutInMs))
            return false;

        std::array<char, 2048> temp;
        int ret=recv(sock, temp.data(), temp.size(), 0);
        if (ret==SOCKET_ERROR || ret==0)
            return false;

        std::ostreambuf_iterator<char> outIter(buffer);
        std::copy(temp.data(), temp.data()+ret, outIter);

        return true;
    }

    void Send(const std::string &str)
    {
        send(sock, &str[0], str.size(), 0);
    }

    void SetNagle(bool enable)
    {
        int flag=(enable?0:1);
        setsockopt(sock, IPPROTO_TCP, TCP_NODELAY, (char*)&flag, sizeof(int));
    }

private:
    SOCKET sock;
};

//wrap a thread
template<typename UserFunc>
class EasyThread
{
public:
    EasyThread()
    {
        thread=0;
        func=0;
    }

    ~EasyThread()
    {
        CloseHandle(thread);
        thread=0;
    }

    void Start(UserFunc threadProc)
    {
        func=threadProc;
        thread=CreateThread(0, 0, ThreadProc, this, 0, 0);
        if (!thread)
            throw EpicFailException("CreateThread() failed.");
    }

    static DWORD WINAPI ThreadProc(void *threadParam)
    {
        EasyThread *self=(EasyThread*)threadParam;
        self->func();
        return 0;
    }

private:
    HANDLE thread;
    UserFunc func;
};


// -- The server

namespace
{
    //settings
    const int MaxThreads=1024;

    //stat tracking
    volatile int TotalRequests=0;
    volatile int CurrentThreadCount=0;

    //how we respond to every request
    std::string ResponseString;

    //global listening socket
    std::shared_ptr<SuperTcpSocket> listenSocket;
}

void MonitorThread()
{
    int lastRequestCount=0;

    while (true)
    {
        Sleep(1000); //not perfect, but this is just a quick hack-up app so I'm not doing fancy timing
        int curTotalRequests=TotalRequests;
        int requestsPerSecond=curTotalRequests-lastRequestCount;

        std::cout<<"Total Requests: "<<curTotalRequests<<".  Threads in use: "<<CurrentThreadCount<<"/"<<MaxThreads<<".  Requests Per Second: "<<requestsPerSecond<<std::endl;

        lastRequestCount=curTotalRequests;
    }
}

void WorkerThread()
{
    while (true)
    {
        SuperTcpSocket sock=accept(*listenSocket, 0, 0);
        if (sock==INVALID_SOCKET)
            continue;

        InterlockedIncrement((volatile LONG*)&CurrentThreadCount);

        sock.SetNagle(false);

        //keep receiving until we have parsed a valid valid request
        std::stringstream request;
        bool sent100ContinueResponse=false;
        bool gotValidResponse=false;
        while (true)
        {
            //grab more and make it all lower case
            if (!sock.ReceiveMore(request, 10000))
            {
                break;
            }

            std::string &str=request.str();
            std::transform(str.begin(), str.end(), str.begin(), std::tolower); //wasteful in the case of multiple packets, but this is just a hacked together temp app

            //search for expect-continue and respond to that
            if (!sent100ContinueResponse && str.find("expect: 100-continue\r\n")!=std::string::npos)
            {
                sent100ContinueResponse=true;
                static std::string continueResponse="HTTP/1.1 100 Continue\r\n\r\n";
                sock.Send(ResponseString);
            }

            //search for content-length
            size_t ind=0;
            int contentLength=-1;
            size_t clStartPos=str.find("content-length");
            if (clStartPos!=std::string::npos)
            {
                size_t clColonPos=str.find(":", clStartPos);
                size_t clEndPos=str.find("\r\n", clStartPos);
                if (clColonPos!=std::string::npos && clEndPos!=std::string::npos)
                {
                    std::string contentLengthString;
                    contentLengthString.insert(contentLengthString.begin(), str.begin()+clColonPos+1, str.begin()+clEndPos);
                    std::stringstream(contentLengthString)>>contentLength;
                }
            }

            //search for the end of the headers
            size_t bodyEndPos=str.find("\r\n\r\n");
            if (bodyEndPos!=std::string::npos)
            {
                //if we have a content-length we need to make sure we have received that many bytes of the body
                if (contentLength==-1)
                {
                    gotValidResponse=true;
                    break;
                }

                if (str.size()-bodyEndPos-4==contentLength)
                {
                    gotValidResponse=true;
                    break;
                }
            }
        }

        //send our response
        if (gotValidResponse)
        {
            sock.Send(ResponseString);
        }

        InterlockedDecrement((volatile LONG*)&CurrentThreadCount);
        InterlockedIncrement((volatile LONG*)&TotalRequests);
    }
}

typedef void voidFunc();

int main()
{
    //Load the response from file
    {
        std::ifstream inFile("response.txt", std::ios::binary|std::ios::in);
        if (!inFile.is_open())
        {
            std::cout<<"Failed to open response.txt"<<std::endl;
            return -1;
        }

        ResponseString=std::string(std::istreambuf_iterator<char>(inFile), std::istreambuf_iterator<char>());
    }

    //init winsock
    WSADATA wsaData;
    WSAStartup(MAKEWORD(2, 2), &wsaData);

    try
    {
        //bind and listen
        listenSocket=std::make_shared<SuperTcpSocket>();
        listenSocket->SetNagle(false);
        listenSocket->Bind(80);
        listenSocket->Listen();
        std::cout<<"Successfully bound to port.  Listening."<<std::endl;

        //start the monitor
        EasyThread<voidFunc*> monitor;
        monitor.Start(MonitorThread);

        //start the worker threads
        std::array<EasyThread<voidFunc*>, MaxThreads> workers;
        for (int i=0; i<MaxThreads; ++i)
        {
            workers[i].Start(WorkerThread);
        }

        //sleep forever
        while (true)
        {
            Sleep(10000);
        }

    }
    catch (EpicFailException &fail)
    {
        std::cout<<"EpicFailException: "<<fail.what()<<std::endl;
        return -1;
    }

    return 0;
}

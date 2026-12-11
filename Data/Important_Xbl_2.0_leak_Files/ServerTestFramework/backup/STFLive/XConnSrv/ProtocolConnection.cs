using System;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using System.Threading;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections;
using System.Globalization;

using xonline.common.mgmt;

namespace ServerTestFramework.LiveService.XConnSrv
{
    public interface IConnectionHandler
    {
        void Init(object ki);
        object Context { get; }

        void Close();
        event EventHandler Closed;
    }

    public interface IProtocol
    {
        IProtocol Consume(object oIn);
        IProtocol Current { get; }
        void Reset();
        bool Anchor { get; set; }
    }

    public sealed class UnhandledExceptionVortex
    {
        private UnhandledExceptionVortex() { }


        public static void CatchFrame(CatchCallback fn)
        {
            try
            {
                fn();
            }
            catch (Exception e)
            {
                if (UnhandledException != null)
                    UnhandledException(fn.Target, new UnhandledExceptionEventArgs(e, false));
                else
                    throw;
            }
        }

        public static void CatchAsyncFrame(AsyncCallback fn, IAsyncResult sy)
        {
            try
            {
                fn(sy);
            }
            catch (Exception e)
            {
                if (UnhandledException != null)
                    UnhandledException(fn.Target, new UnhandledExceptionEventArgs(e, false));
                else
                    throw;
            }
        }

        public static void CatchEventFrame(EventHandler fn, object oSender, EventArgs ev)
        {
            try
            {
                fn(oSender, ev);
            }
            catch (Exception e)
            {
                if (UnhandledException != null)
                    UnhandledException(fn.Target, new UnhandledExceptionEventArgs(e, false));
                else
                    throw;
            }
        }

        public static event UnhandledExceptionEventHandler UnhandledException;

        public delegate void CatchCallback();
    }

    public class ParserBase
    {
        public ParserBase(IProtocol pParent)
        {
            if (pParent == null)
                throw new ArgumentNullException("pParent");

            this.pParent = pParent;
        }

        protected ParserBase()
        {
            this.pParent = (IProtocol)this;
        }


        public void Reset()
        {
            if (fResetting)
                return;

            fResetting = true;
            OnReset();
            if (!pParent.Anchor)
                pParent.Reset();
            fResetting = false;
        }

        public bool Anchor
        {
            get
            {
                return fAnchor;
            }

            set
            {
                fAnchor = value;
            }
        }

        public virtual IProtocol Current
        {
            get
            {
                if (fAnchor)
                    return null;

                IProtocol protox = pParent.Current;
                return protox == null || object.ReferenceEquals(protox, this) ? null : protox;
            }
        }

        protected virtual void OnReset() { }

        protected IProtocol Chain(object oRes)
        {
            OnReset();
            pParent = pParent.Consume(oRes);

            if (pParent == null)
                return null;
            if (!fAnchor)
                return (IProtocol)this;
            IProtocol pNew = pParent.Current;
            return pNew == null ? (IProtocol)this : pNew;
        }

        protected IProtocol FindRoot(IProtocol proto)
        {
            IProtocol pLast = null;
            while (proto != null)
            {
                pLast = proto;
                proto = proto.Current;
            }
            return pLast;
        }

        protected IProtocol pParent;

        private bool fAnchor;
        private bool fResetting;
    }

    public abstract class BufferProtocol :
    ParserBase,
    IProtocol
    {
        protected BufferProtocol(IProtocol pParent)
            :
            base(pParent)
        { }

        protected BufferProtocol() { }


        public unsafe abstract BufferProtocol Consume(byte* parbIn, uint cbIn);

        public BufferProtocol Consume(byte[] arbIn)
        {
            return Consume(arbIn, arbIn.Length);
        }

        public unsafe BufferProtocol Consume(byte[] arbIn, int cbIn)
        {
            // stackfix
            fixed (byte* parb = arbIn)
                return Consume(parb, (uint)cbIn);
        }

        IProtocol IProtocol.Consume(object oIn)
        {
            if (oIn.GetType() != typeof(byte[]))
            {
                Debug.WriteLine("Non-byte[] passed to BufferProtocol.", "ProtocolViolation");
                return null;
            }

            return Consume((byte[])oIn);
        }
    }

    public abstract class PartialBufferProtocol : BufferProtocol
    {
        protected PartialBufferProtocol(IProtocol pParent)
            :
            base(pParent)
        { }

        protected PartialBufferProtocol() { }


        public unsafe abstract BufferProtocol Consume(ref byte* parbIn, ref uint cbIn);

        public unsafe override BufferProtocol Consume(byte* parbIn, uint cbIn)
        {
            BufferProtocol protox = Consume(ref parbIn, ref cbIn);
            if (protox == null)
                return null;
            if (cbIn == 0 || parbIn == null)
                return protox;
            return protox.Consume(parbIn, cbIn);
        }
    }

    // simple parser copies bytes directly into a new buffer
    public class FixedLengthByteArrayParser :
        PartialBufferProtocol
    {
        public FixedLengthByteArrayParser(IProtocol pParent, int cbExpected)
            :
            base(pParent)
        {
            if (cbExpected <= 0)
                throw new ArgumentException("Expected byte array length cannot be negative or Zero.", "cbExpected");

            this.cbExpected = cbExpected;
            acbs = new byte[cbExpected];
            acccb = 0;
        }


        public unsafe override BufferProtocol Consume(ref byte* parbIn, ref uint cbIn)
        {
            bool fDone = false;
            fixed (byte* pacbsx = &acbs[acccb])
            {
                byte* pacbs = pacbsx;
                while (cbIn > 0)
                {
                    cbIn--;
                    *(pacbs++) = *(parbIn++);
                    acccb++;
                    if (acccb >= cbExpected)
                    {
                        fDone = true;
                        break;
                    }
                }
            }
            if (fDone)
                return (BufferProtocol)Chain(acbs);

            return this;
        }

        protected override void OnReset()
        {
            acccb = 0;
            acbs = new byte[cbExpected];
        }

        private byte[] acbs;
        private int acccb;
        private int cbExpected;
    }

    public class ProtocolSequence :
    ParserBase,
    IProtocol
    {
        public ProtocolSequence(IProtocol pParent)
            :
            base(pParent)
        {
            Anchor = true;
        }


        public void SetProtocols(IProtocol[] arproto)
        {
            if (arproto == null)
                throw new ArgumentNullException("arproto");
            if (this.arproto != null)
                throw new InvalidOperationException("SetProtocols() has already been called.");

            this.arproto = arproto;
            aro = new object[arproto.Length];

            for (int i = 0; i < arproto.Length; i++)
                arproto[i].Anchor = true;
        }

        public override IProtocol Current
        {
            get
            {
                IProtocol protox = pParent.Current;
                return protox == null || object.ReferenceEquals(protox, this) ? arproto[iCur] : FindRoot(protox);
            }
        }

        public IProtocol Consume(object oIn)
        {
            aro[iCur++] = oIn;
            if (iCur < aro.Length)
                return this;

            if (OnDone())
                return this;
            if (Chain(this) == null)
                return null;
            return this;
        }

        protected virtual bool OnDone()
        {
            return false;
        }

        protected override void OnReset()
        {
            if (iCur < arproto.Length)
                arproto[iCur].Reset();
            iCur = 0;
        }

        public object[] Data
        {
            get
            {
                return aro;
            }
        }


        private IProtocol[] arproto;
        private object[] aro;
        private int iCur;
    }

    public abstract class ProtocolConnectionBase :
        PartialBufferProtocol,
        IConnectionHandler,
        IProtocol
    {
        protected ProtocolConnectionBase(Socket sk)
        {
            try
            {
                if(s_fCountersInitialized)
                {
                    ProtocolConnectionCounters.Total.SocketsOpen.Increment();
                }
            }
            catch
            {
                // ignore if counters are not installed
                s_fCountersInitialized = false;
            }

            this.sk = sk;

            fnSendCallback = new AsyncCallback(SendCallback);
            fnSendCallbackEP = new AsyncCallback(SendCallbackEP);
            fnReceiveCallback = new AsyncCallback(ReceiveCallback);
            fnReceiveCallbackEP = new AsyncCallback(ReceiveCallbackEP);

            syClose = new ReaderWriterLock();
        }

        public void Init(object ki)
        {
            if(Interlocked.Increment(ref fInited) != 1)
                throw new InvalidOperationException("Init() has already been called.");
            if(fClosed)
                throw new ObjectDisposedException("Socket already closed when Init() called.");

            pProto = FindRoot(this) as BufferProtocol;
            if(pProto == null)
                throw new InvalidCastException("ProtocolConnectionBase must have a BufferProtocol as the root protocol.");

            this.ki = ki;

            cbBytesPerReceive = 1600;
            int cReceiveBuffers = 5;
            OnInit(ref cReceiveBuffers, ref cbBytesPerReceive);
            if(cbBytesPerReceive <= 0 || cReceiveBuffers < 2)
                throw new InvalidOperationException("Must have more than one buffer of at least one byte.");

            arctxtReceiveBuffers = new ReceiveContext[cReceiveBuffers];
            arbMasterReceiveBuffer = PinnableBuffer.Alloc(arctxtReceiveBuffers.Length * cbBytesPerReceive);
            weakMasterReceiveBuffer = GCHandle.Alloc(arbMasterReceiveBuffer, GCHandleType.Weak);
            iReceiveExpected = -1;
            cReceivesGoing = arctxtReceiveBuffers.Length;

            lock(arctxtReceiveBuffers)
            {
                for(int i = 0; i < arctxtReceiveBuffers.Length; i++)
                {
                    arctxtReceiveBuffers[i] = new ReceiveContext(i);
                    PostReceive(arctxtReceiveBuffers[i]);
                }
                iReceiveExpected = 0;
            }
        }

        protected virtual void OnInit(ref int cReceiveBuffers, ref int cbBytesPerReceive) { }


        public object Context
        {
            get
            {
                return ki;
            }
        }


        // Typically one or other Consume will be overridden.
        public unsafe override BufferProtocol Consume(ref byte* parbIn, ref uint cbIn)
        {
            return null;
        }

        // If this one is overridden, overridders should call the base in order to fire the event.
        public virtual IProtocol Consume(object oIn)
        {
            if(Consumed != null)
                Consumed(this, new ConsumedEventArgs(oIn));
            return null;
        }


        // Events and supporting classes

        public event ConsumedEventHandler Consumed;

        public delegate void ConsumedEventHandler(object oSender, ConsumedEventArgs oArgs);

        public class ConsumedEventArgs :
            EventArgs
        {
            public ConsumedEventArgs(object oIn)
            {
                this.oIn = oIn;
            }

            public object In
            {
                get
                {
                    return oIn;
                }
            }


            private readonly object oIn;
        }


        public event BytesReceivedEventHandler BytesReceived;

        public delegate void BytesReceivedEventHandler(object oSender, BytesReceivedEventArgs oArgs);

        public class BytesReceivedEventArgs :
            EventArgs
        {
            public BytesReceivedEventArgs(PinnableBuffer arbBuffer, int iOffset, int cbLength)
            {
                this.arbBuffer = arbBuffer;
                this.iOffset = iOffset;
                this.cbLength = cbLength;
            }

            public PinnableBuffer Buffer
            {
                get
                {
                    return arbBuffer;
                }
            }

            public int Offset
            {
                get
                {
                    return iOffset;
                }
            }

            public int Length
            {
                get
                {
                    return cbLength;
                }
            }


            private PinnableBuffer arbBuffer;
            private int iOffset;
            private int cbLength;
        }


        public event EventHandler Closed;

        public virtual void Close()
        {
            if(fClosed)
                return;

            syClose.AcquireWriterLock(-1);
            bool fWasClosed = fClosed;
            fClosed = true;
            try
            {
                if(!fWasClosed)
                    OnClose(this, new EventArgs());
            }
            finally
            {
                syClose.ReleaseWriterLock();
                if(!fWasClosed)
                {
                    try
                    {
                        if(s_fCountersInitialized)
                        {
                            ProtocolConnectionCounters.Total.SocketsOpen.Decrement();
                        }
                    }
                    catch
                    {
                        // ignore if counters are not installed
                        s_fCountersInitialized = false;
                    }
                    sk.Close();
                }
            }
        }

        protected virtual void OnClose(object oSender, EventArgs oArgs)
        {
            if(Closed != null)
                Closed(oSender, oArgs);
        }

        public bool Connected
        {
            get
            {
                return !fClosed;
            }
        }

        ~ProtocolConnectionBase()
        {
            try
            {
                if (s_fCountersInitialized)
                {
                    ProtocolConnectionCounters.Total.SocketsAbandoned.Increment();
                }
            }
            catch
            {
                // ignore if counters are not installed
                s_fCountersInitialized = false;
            }

            if(weakMasterReceiveBuffer.IsAllocated)
            {
                PinnableBuffer arb = (PinnableBuffer) weakMasterReceiveBuffer.Target;
                weakMasterReceiveBuffer.Free();

                if(arb != null)
                    arb.Free();
            }
            try
            {
                if(s_fCountersInitialized)
                {
                    if (!fClosed)
                        ProtocolConnectionCounters.Total.SocketsOpen.Decrement();
                }
            }
            catch
            {
                // ignore if counters are not installed
                s_fCountersInitialized = false;
            }
        }


        public Socket Socket
        {
            get
            {
                return sk;
            }
        }


        protected virtual void OnSendComplete(ISendContext ctxt, bool fSuccess) { }


        public interface ISendContext
        {
            byte[] Buffer { get; }
            int Sent { get; }
            int Length { get; }

            void JustSent(int cb);

            uint SeqNum { set;}
        }

        public abstract class SendContextBase :
            ISendContext
        {
            public abstract byte[] Buffer { get; }
            public abstract int Length { get; }

            public int Sent
            {   
                get
                {
                    return cbSent;
                }
            }

            public void JustSent(int cb)
            {
                if(cbSent + cb > Length)
                    throw new InvalidOperationException("More bytes sent than there are in the buffer.");

                cbSent += cb;
            }

            public virtual uint SeqNum
            {
                set{}
            } 

            protected int cbSent;
        }

        protected class SendContext :
            SendContextBase
        {
            protected SendContext() { }

            public SendContext(byte[] arb) :
                this(arb, 0, arb.Length)
            { }

            public SendContext(byte[] arb, int i, int cb)
            {
                this.arb = arb;
                this.cb = i + cb;
                cbSent = i;
            }

            public override byte[] Buffer
            {
                get
                {
                    return arb;
                }
            }

            public override int Length
            {
                get
                {
                    return cb;
                }
            }


            private byte[] arb;
            private int cb;
        }

        private class ReceiveContext
        {
            public ReceiveContext(int nOrder)
            {
                this.nOrder = nOrder;
            }

            public int nOrder;
            public int cbPending;
        }

        private void DoneReceiving(ReceiveContext ctxt)
        {
            if(ctxt.nOrder == -1)
                throw new InvalidOperationException("Receive buffer doubly-freed.");

            ctxt.nOrder = -1;
            int c = Interlocked.Decrement(ref cReceivesGoing);
            if(c == 0)
            {
                weakMasterReceiveBuffer.Free();
                arbMasterReceiveBuffer.Free();
                arbMasterReceiveBuffer = null;

                OnProtocolShutdown();

                GC.SuppressFinalize(this);
            }
        }

        protected virtual void OnProtocolShutdown() { }


        // helpers

        protected void Shutdown()
        {
            if(fClosed)
                return;

            syClose.AcquireReaderLock(-1);
            try
            {
                if(!fClosed)
                {
                    sk.Shutdown(SocketShutdown.Send);
                    try
                    {
                        if(s_fCountersInitialized)
                        {
                            ProtocolConnectionCounters.Total.SocketShutdown.Increment();
                        }
                    }
                    catch
                    {
                        // ignore if counters are not installed
                        s_fCountersInitialized = false;
                    }
                }
            }
            catch(SocketException)
            {
                syClose.ReleaseReaderLock();
                try
                {
                    if(s_fCountersInitialized)
                    {
                        ProtocolConnectionCounters.Total.SocketExceptions.Increment();
                    }
                }
                catch
                {
                    // ignore if counters are not installed
                    s_fCountersInitialized = false;
                }
                Close();
            }
            catch
            {
                syClose.ReleaseReaderLock();
                try
                {
                    Close();
                }
                catch { }
                throw;
            }
            syClose.ReleaseReaderLock();
        }

        private void PostReceive(ReceiveContext ctxt)
        {
            if(fClosed)
            {
                DoneReceiving(ctxt);
                return;
            }

            bool fWasClosed;
            syClose.AcquireReaderLock(-1);
            try
            {
                fWasClosed = fClosed;
                if(!fWasClosed)
                {
                    sk.BeginReceive(arbMasterReceiveBuffer.Buffer, arbMasterReceiveBuffer.Index + ctxt.nOrder * cbBytesPerReceive,
                        cbBytesPerReceive, SocketFlags.None, fnReceiveCallbackEP, ctxt);
                    try
                    {
                        if (s_fCountersInitialized)
                        {
                            ProtocolConnectionCounters.Total.ReadsPending.Increment();
                        }
                    }
                    catch
                    {
                        // ignore if counters are not installed
                        s_fCountersInitialized = false;
                    }
                }
            }
            catch(SocketException)
            {
                syClose.ReleaseReaderLock();
                try
                {
                    if (s_fCountersInitialized)
                    {
                        ProtocolConnectionCounters.Total.SocketExceptions.Increment();
                    }
                }
                catch
                {
                    // ignore if counters are not installed
                    s_fCountersInitialized = false;
                }
                Close();

                DoneReceiving(ctxt);

                return;
            }
            catch
            {
                syClose.ReleaseReaderLock();
                try
                {
                    Close();
                }
                catch { }
                try
                {
                    DoneReceiving(ctxt);
                }
                catch { }
                throw;
            }
            syClose.ReleaseReaderLock();

            if(fWasClosed)
                DoneReceiving(ctxt);
        }

        protected void PostSend(ISendContext pctxt)
        {
            if(fClosed)
            {
                OnSendComplete(pctxt, false);
                return;
            }

            bool fWasClosed;
            syClose.AcquireReaderLock(-1);
            try
            {
                fWasClosed = fClosed;
                if (!fWasClosed)
                {
                    sk.BeginSend(pctxt.Buffer, pctxt.Sent, pctxt.Length - pctxt.Sent, SocketFlags.None, fnSendCallbackEP, pctxt);
                    try
                    {
                        if (s_fCountersInitialized)
                        {
                            ProtocolConnectionCounters.Total.WritesPending.Increment();
                        }
                    }
                    catch
                    {
                        // ignore if counters are not installed
                        s_fCountersInitialized = false;
                    }                }
            }
            catch(SocketException)
            {
                syClose.ReleaseReaderLock();
                try
                {
                    if(s_fCountersInitialized)
                    {
                        ProtocolConnectionCounters.Total.SocketExceptions.Increment();
                    }
                }
                catch
                {
                    // ignore if counters are not installed
                    s_fCountersInitialized = false;
                }
                Close();

                OnSendComplete(pctxt, false);

                return;
            }
            catch
            {
                syClose.ReleaseReaderLock();
                try
                {
                    Close();
                }
                catch { }
                try
                {
                    OnSendComplete(pctxt, false);
                }
                catch { }
                throw;
            }
            syClose.ReleaseReaderLock();

            if(fWasClosed)
                OnSendComplete(pctxt, false);
        }

        // handlers

        private void ReceiveCallbackEP(IAsyncResult sy)
        {
            UnhandledExceptionVortex.CatchAsyncFrame(fnReceiveCallback, sy);
            try
            {
                if(s_fCountersInitialized)
                {
                    ProtocolConnectionCounters.Total.ReadsPending.Decrement();
                    ProtocolConnectionCounters.Total.ReadsCompleted.Increment();
                }
            }
            catch
            {
                // ignore if counters are not installed
                s_fCountersInitialized = false;
            }
        }

        private void ReceiveCallback(IAsyncResult sy)
        {
            ReceiveContext ctxt = (ReceiveContext) sy.AsyncState;

            if(fClosed)
            {
                DoneReceiving(ctxt);
                return;
            }

            // First find out what happened on this receive.
            int cb = 0;
            syClose.AcquireReaderLock(-1);
            try
            {
                if(!fClosed)
                    cb = sk.EndReceive(sy);
                try
                {
                    if(s_fCountersInitialized)
                    {
                        ProtocolConnectionCounters.Total.BytesRead.IncrementBy(cb);
                    }
                }
                catch
                {
                    // ignore if counters are not installed
                    s_fCountersInitialized = false;
                }
            }
            catch(SocketException)
            {
                syClose.ReleaseReaderLock();
                try
                {
                    Close();
                }
                finally
                {
                    DoneReceiving(ctxt);
                    try
                    {
                        if(s_fCountersInitialized)
                        {
                            ProtocolConnectionCounters.Total.SocketExceptions.Increment();
                        }
                    }
                    catch
                    {
                        // ignore if counters are not installed
                        s_fCountersInitialized = false;
                    }
                }
                return;
            }
            catch
            {
                syClose.ReleaseReaderLock();
                try
                {
                    Close();
                }
                catch { }
                DoneReceiving(ctxt);
                throw;
            }
            syClose.ReleaseReaderLock();

            // If cb is zero, either the socket was already closed or it needs to be.
            if(cb == 0)
            {
                try
                {
                    Close();
                }
                finally
                {
                    DoneReceiving(ctxt);
                }
                return;
            }

            // receives can complete out-of-order, so we need to re-order them.
            // all the buffers are in this circular array.  lock it, and see if we're next.
            // if so, process, otherwise leave it as queued.
            // try not to lock in the regular case.
            if(iReceiveExpected != ctxt.nOrder)
            {
                lock(arctxtReceiveBuffers)
                {
                    if(iReceiveExpected != ctxt.nOrder)
                    {
                        ctxt.cbPending = cb;

                        // If the next buffer is the one being processed, it means we looped,
                        // so all buffers have been exhausted.  Take that as a sign that this guy
                        // should be disconnected (the socket will start thrashing anyway).
                        if((ctxt.nOrder + 1) % arctxtReceiveBuffers.Length == iReceiveExpected)
                        {
                            Close();
                            try
                            {
                                if(s_fCountersInitialized)
                                {
                                    ProtocolConnectionCounters.Total.SocketsThrottled.Increment();
                                }
                            }
                            catch
                            {
                                // ignore if counters are not installed
                                s_fCountersInitialized = false;
                            }
                        }

                        return;
                    }
                }
            }

            // Loop through pending receives.  If something happens, make sure to DoneReceiving() all pending completions.
            try
            {
                while(cb != 0)
                {
                    if(BytesReceived != null)
                        BytesReceived(this, new BytesReceivedEventArgs(arbMasterReceiveBuffer, ctxt.nOrder * cbBytesPerReceive, cb));

                    if(pProto != null)
                    {
                        unsafe
                        {
                            pProto = pProto.Consume(arbMasterReceiveBuffer.Pointer + ctxt.nOrder * cbBytesPerReceive, (uint) cb);
                        }

                        if(pProto == null)
                        {
                            //if(Logger.LogErrorMessages)
                            //{
                            //    unsafe
                            //    {
                            //        string sBytesReceived = new string((sbyte*)(arbMasterReceiveBuffer.Pointer + ctxt.nOrder * cbBytesPerReceive), 0, cb );
                            //        Logger.Warn(313, "Protocol Violation:\r\nReceived Bytes:\r\n" + sBytesReceived);
                            //    }
                            //}

                            try
                            {
                                if(s_fCountersInitialized)
                                {
                                    ProtocolConnectionCounters.Total.ProtocolViolations.Increment();
                                }
                            }
                            catch
                            {
                                // ignore if counters are not installed
                                s_fCountersInitialized = false;
                            }
                            Close();
                        }
                    }

                    // no option but to lock here.  once we increase the target, we have to post our receive
                    // next, so in the same lock.
                    lock(arctxtReceiveBuffers)
                    {
                        ReceiveContext xctxt = ctxt;
                        iReceiveExpected = (iReceiveExpected + 1) % arctxtReceiveBuffers.Length;
                        ctxt = arctxtReceiveBuffers[iReceiveExpected];
                        cb = ctxt.cbPending;
                        if(cb == 0)
                            ctxt = null;
                        else
                            ctxt.cbPending = 0;
                        PostReceive(xctxt);
                    }
                }
            }
            catch
            {
                try
                {
                    Close();
                }
                catch { }

                try
                {
                    if(ctxt != null)
                        DoneReceiving(ctxt);
                }
                catch { }

                lock(arctxtReceiveBuffers)
                {
                    while(true)
                    {
                        iReceiveExpected = (iReceiveExpected + 1) % arctxtReceiveBuffers.Length;
                        ctxt = arctxtReceiveBuffers[iReceiveExpected];
                        if(ctxt.cbPending == 0)
                            break;

                        try
                        {
                            ctxt.cbPending = 0;
                            DoneReceiving(ctxt);
                        }
                        catch { }
                    }
                }

                throw;
            }
        }

        private void SendCallbackEP(IAsyncResult sy)
        {
            UnhandledExceptionVortex.CatchAsyncFrame(fnSendCallback, sy);
            try
            {
                if(s_fCountersInitialized)
                {
                    ProtocolConnectionCounters.Total.WritesPending.Decrement();
                    ProtocolConnectionCounters.Total.SendComplete.Increment();
                }
            }
            catch
            {
                // ignore if counters are not installed
                s_fCountersInitialized = false;
            }
        }

        private void SendCallback(IAsyncResult sy)
        {
            ISendContext pctxt = (ISendContext) sy.AsyncState;
            int cb = 0;

            syClose.AcquireReaderLock(-1);
            try
            {
                if(!fClosed)
                    cb = sk.EndSend(sy);
                try
                {
                    if(s_fCountersInitialized)
                    {
                        ProtocolConnectionCounters.Total.BytesSent.IncrementBy(cb);
                    }
                }
                catch
                {
                    // ignore if counters are not installed
                    s_fCountersInitialized = false;
                }
            }
            catch(SocketException)
            {
                syClose.ReleaseReaderLock();
                try
                {
                    if(s_fCountersInitialized)
                    {
                        ProtocolConnectionCounters.Total.SocketExceptions.Increment();
                    }
                }
                catch
                {
                    // ignore if counters are not installed
                    s_fCountersInitialized = false;
                }

                try
                {
                    Close();
                }
                finally
                {
                    OnSendComplete(pctxt, false);
                }
                return;
            }
            catch
            {
                syClose.ReleaseReaderLock();
                try
                {
                    Close();
                }
                catch { }
                try
                {
                    OnSendComplete(pctxt, false);
                }
                catch { }
                throw;
            }
            syClose.ReleaseReaderLock();

            try
            {
                pctxt.JustSent(cb);
            }
            catch
            {
                try
                {
                    Close();
                }
                catch { }
                try
                {
                    OnSendComplete(pctxt, false);
                }
                catch { }
                throw;
            }
            if(pctxt.Sent < pctxt.Length)
                PostSend(pctxt);
            else
                OnSendComplete(pctxt, true);
        }

        static public bool s_fCountersInitialized = true;
        private readonly Socket sk;
        private object ki;
        private BufferProtocol pProto;
        private int fInited;

        private ReceiveContext[] arctxtReceiveBuffers;
        private int iReceiveExpected;
        private PinnableBuffer arbMasterReceiveBuffer;
        private GCHandle weakMasterReceiveBuffer;
        private int cReceivesGoing;
        private int cbBytesPerReceive;

        private bool fClosed;
        private readonly ReaderWriterLock syClose;

        private readonly AsyncCallback fnSendCallback;
        private readonly AsyncCallback fnSendCallbackEP;
        private readonly AsyncCallback fnReceiveCallback;
        private readonly AsyncCallback fnReceiveCallbackEP;
    }

    [XomPerformanceCounterCategoryAttr( "STF: Connection Server Test", "XBox Live Connection Server Test: Network" )]
    public class ProtocolConnectionCounters : XomPerformanceCounterCategory
    {
        static public ProtocolConnectionCounters Total = new ProtocolConnectionCounters();

        [XomPerformanceCounterAttr(
            "Sockets Open",
            "The number of open sockets.  This counter is a snapshot.",
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter SocketsOpen;

        [XomPerformanceCounterAttr(
            "Sockets Abandoned /sec",
            "The number of socket connections garbage collected before being fully shut down per second.",
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter SocketsAbandoned;

        [XomPerformanceCounterAttr(
            "Socket Exceptions /sec",
            "The number of SocketException exceptions per second.  (The client is disconnected, although usually this occurs because the client already did.)",
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter SocketExceptions;

        [XomPerformanceCounterAttr(
            "Sockets Shut Down /sec",
            "The number of socket connections to have Shutdown() called per second.",
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter SocketShutdown;

        [XomPerformanceCounterAttr(
           "Socket Reads Pending",
           "The number of outstanding socket reads.  This counter is a snapshot.",
           PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter ReadsPending;

        [XomPerformanceCounterAttr(
            "Bytes Read /sec",
            "The number of bytes read and consumed per second.",
            PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter BytesRead;

        [XomPerformanceCounterAttr(
            "Reads completed /sec",
            "The number of reads completed per second.",
            PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter ReadsCompleted;

        [XomPerformanceCounterAttr(
            "Socket Writes Pending",
            "The number of outstanding socket writes.  This counter is a snapshot.",
            PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter WritesPending;

        [XomPerformanceCounterAttr(
            "Bytes Sent /sec",
            "The number of bytes sent per second.",
            PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter BytesSent;

        [XomPerformanceCounterAttr(
            "Send Completions /sec",
            "The number sends completing per second.",
            PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter SendComplete;

        [XomPerformanceCounterAttr(
            "Socket Protocol Violations /sec",
           "The number of clients disconnected due to protocol violations per second.",
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter ProtocolViolations;

        [XomPerformanceCounterAttr(
          "Sockets Throttled /sec",
          "The number of socket connections closed due to receive-buffer exhaustion per second.",
           PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter SocketsThrottled;

        [XomPerformanceCounterAttr(
           "Backing Buffer Bytes Free",
           "The number of unused bytes within all allocated backing buffers.  This counter is a snapshot.",
            PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter FreeBytes;

        [XomPerformanceCounterAttr(
           "Backing Buffers Allocated",
           "The number of 75k backing buffers allocated.  This counter is a snapshot.", 
           PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter BackingBuffers;

    }
}

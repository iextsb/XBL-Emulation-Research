using System;
using System.Threading;
using System.Runtime.InteropServices;
using System.Globalization;

using xonline.common.mgmt;

namespace xonline.common.service 
{
   [ComVisible(false)]
   public sealed class XboxLiveThread {
      public XboxLiveThread(ParameterizedThreadStart start) {
         if (null == start)
            throw new ArgumentNullException("start");

         innerThread = new Thread(
            new ParameterizedThreadStart(delegate(object obj) { ThreadWrapper(start, obj); })
         );
      }

      public XboxLiveThread(ThreadStart start) {
         if (null == start)
            throw new ArgumentNullException("start");

         innerThread = new Thread(
            new ThreadStart(delegate { ThreadWrapper(start); })
         );
      }
      
      public XboxLiveThread(ParameterizedThreadStart start, int maxStackSize) {
         if (null == start)
            throw new ArgumentNullException("start");

         innerThread = new Thread(
            new ParameterizedThreadStart(delegate(object obj) { ThreadWrapper(start, obj); }), 
            maxStackSize);
      }

      public XboxLiveThread(ThreadStart start, int maxStackSize) {
         if (null == start)
            throw new ArgumentNullException("start");

         innerThread = new Thread(
            new ThreadStart(delegate { ThreadWrapper(start); }), 
            maxStackSize);
      }

      #region Arbitrated Thread Instance Members
      public void Abort() {
         InnerThread.Abort();
      }

      public void Abort(object stateInfo) {
         InnerThread.Abort(stateInfo);
      }

      public ApartmentState GetApartmentState() {
         return InnerThread.GetApartmentState();
      }

      [ObsoleteAttribute("Thread.GetCompressedStack is no longer supported. Please use the System.Threading.CompressedStack class")]
      public CompressedStack GetCompressedStack() {
         return InnerThread.GetCompressedStack();
      }

      public void Interrupt() {
         InnerThread.Interrupt();
      }

      public void Join() {
         InnerThread.Join();
      }

      public bool Join(int millisecondsTimeout) {
         return InnerThread.Join(millisecondsTimeout);
      }

      public bool Join(TimeSpan timeout) {
         return InnerThread.Join(timeout);
      }

      [ObsoleteAttribute("Thread.Resume has been deprecated.  Please use other classes in System.Threading, such as Monitor, Mutex, Event, and Semaphore, to synchronize Threads or protect resources.  http://go.microsoft.com/fwlink/?linkid=14202", false)]
      public void Resume() {
         InnerThread.Resume();
      }

      public void SetApartmentState(ApartmentState state) {
         InnerThread.SetApartmentState(state);
      }

      [ObsoleteAttribute("Thread.SetCompressedStack is no longer supported. Please use the System.Threading.CompressedStack class")]
      public void SetCompressedStack(CompressedStack stack) {
         InnerThread.SetCompressedStack(stack);
      }

      public void Start() {
         InnerThread.Start();
      }

      public void Start(Object parameter) {
         InnerThread.Start(parameter);
      }

      [ObsoleteAttribute("Thread.Suspend has been deprecated.  Please use other classes in System.Threading, such as Monitor, Mutex, Event, and Semaphore, to synchronize Threads or protect resources.  http://go.microsoft.com/fwlink/?linkid=14202", false)]
      public void Suspend() {
         InnerThread.Suspend();
      }

      public bool TrySetApartmentState(ApartmentState state) {
         return InnerThread.TrySetApartmentState(state);
      }

      [ObsoleteAttribute("The ApartmentState property has been deprecated.  Use GetApartmentState, SetApartmentState or TrySetApartmentState instead.", false)]
      public ApartmentState ApartmentState {
         get { return InnerThread.ApartmentState; }
         set { InnerThread.ApartmentState = value; }
      }

      public CultureInfo CurrentCulture {
         get { return InnerThread.CurrentCulture; }
         set { InnerThread.CurrentCulture = value; }
      }

      public CultureInfo CurrentUICulture {
         get { return InnerThread.CurrentUICulture; }
         set { InnerThread.CurrentUICulture = value; }
      }

      public ExecutionContext ExecutionContext {
         get { return InnerThread.ExecutionContext; }
      }

      public bool IsAlive {
         get { return InnerThread.IsAlive; }
      }

      public bool IsBackground {
         get { return InnerThread.IsBackground; }
         set { InnerThread.IsBackground = value; }
      }

      public bool IsThreadPoolThread {
         get { return InnerThread.IsThreadPoolThread; }
      }

      public int ManagedThreadId {
         get { return InnerThread.ManagedThreadId; }
      }

      public string Name {
         get { return InnerThread.Name; }
         set { InnerThread.Name = value; }
      }

      public ThreadPriority Priority {
         get { return InnerThread.Priority; }
         set { InnerThread.Priority = value; }
      }

      public ThreadState ThreadState {
         get { return InnerThread.ThreadState; }
      }
      #endregion

      #region Private Wrapper Members
      private void HandleException(Exception e) {
         try {
            Xom.NtEvent(XEvent.Id.UNHANDLED_THREAD_EXCEPTION, e,
               "XboxLiveThread - unhandled exception"
            );
         }
         catch (Exception) { /* crap */ }
      }

      private void ThreadWrapper(ThreadStart start) {
         try {
            start();
         }
         catch (ThreadAbortException) { throw; }
         catch (Exception e) {
            HandleException(threadException = e);
         }
      }

      private void ThreadWrapper(ParameterizedThreadStart start, object obj) {
         try {
            start(obj);
         }
         catch (ThreadAbortException) { throw; }
         catch (Exception e) {
            HandleException(threadException = e);
         }
      }
      #endregion

      public Thread InnerThread {
         get { return innerThread; }
      }

      public Exception ThreadException {
         get { return threadException; }
         set { threadException = value; }
      }

      private Thread innerThread;
      private Exception threadException;
   }
}

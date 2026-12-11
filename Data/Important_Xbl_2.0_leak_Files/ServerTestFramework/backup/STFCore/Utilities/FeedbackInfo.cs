
using System;
using System.Threading;
using System.Collections;
using ServerTestFramework;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// Create new SleepInfo objects to key off some user feedback
    /// sleep in the GUI/Console/Etc.
    /// 
    /// E.G: 
    ///		new SleepInfo("Waiting for server", 15 * 1000);
    ///		
    ///		This will sleep for 15 seconds while providing some progress
    ///		feedback to the user.
    /// </summary>
    public class SleepInfo
    {
        private uint _SleepStep;
        private uint _SleepValue;
        private uint _SleepTotal;
        private string _Title;

        /// <summary>
        /// Create new sleep info object, this will auto-induce sleep.
        /// </summary>
        /// <param name="title">Title of the feedback widget</param>
        /// <param name="millis">Milliseconds to sleep</param>
        public SleepInfo(string title, uint millis) : base()
        {
            if(millis < 1000)
            {
                throw new ArgumentException("Sleeps of less than a second specified, consider using Thread.Sleep() instead");
            }

            _Title = title;
            _SleepValue = 0;
            _SleepTotal = millis;
            _SleepStep = 100;
            Start();
        }

        // Start the internal timer and progress indication.
        private void Start()
        {
            ProgressFeedbackHandle fbh = FeedbackManager.Instance.CreateProgressFeedback(_Title);

            while(_SleepValue < _SleepTotal)
            {
                fbh.SetProgress(_SleepValue, _SleepTotal);
                Thread.Sleep((int)_SleepStep);
                _SleepValue += _SleepStep;
            }

            fbh.SetProgress(_SleepTotal, _SleepTotal);
            FeedbackManager.Instance.ReleaseProgressFeedback(fbh);
        }
    }

    /// <summary>
    /// ProgressInfo object provide fine grained control over
    /// the display of an elapsed task. 
    /// 
    /// E.G.: 
    /// 
    ///		ProgressInfo progress = new ProgressInfo("Creating objects", 100, 1);
    ///		
    ///		for(int i = 0; i &lt; 100; ++i)
    ///		{
    ///			progress.Step();
    ///		}
    ///		
    ///		If you are unsure of if your progress is finished you should call Finish()
    ///		to ensure that the progress handle is cleaned up internally.
    ///		
    ///		If you step up to or over the maximum value the progress info handle will 
    ///		be automatically cleaned up.
    ///		
    /// </summary>
    public class ProgressInfo
    {
        private string _Title;
        private uint _Total;
        private uint _Value;
        private uint _Step;
        private ProgressFeedbackHandle _Handle;

        /// <summary>
        /// Create a new progress info feedback object.
        /// </summary>
        /// <param name="title">Title as it should appear to the user</param>
        /// <param name="total">Total number of items before completion</param>
        /// <param name="step">Ammount to step per call to Step()</param>
        public ProgressInfo(string title, uint total, uint step)
        {
            _Title = title;
            _Total = total;
            _Value = 0;
            _Step = step;
            _Handle = FeedbackManager.Instance.CreateProgressFeedback(_Title); 
            _Handle.SetProgress(_Value, _Total);
        }

        // Release the handle back to the manager
        private void ReleaseHandle()
        {
            if(_Handle != null)
            {
                FeedbackManager.Instance.ReleaseProgressFeedback(_Handle);
                _Handle = null;
            }
        }

        /// <summary>
        /// Change the user visible message.
        /// </summary>
        /// <param name="message">Message as it should appear to the user</param>
        public void SetMessage(string message)
        {
            if(_Handle != null)
            {
                _Handle.SetMessage(message);
            }
        }

        /// <summary>
        /// Step one 'Step' unit. See the constructor.
        /// </summary>
        public void Step()
        {
            _Value += _Step;

            if(null != _Handle)
            {
                if(_Value >= _Total)
                {
                    _Handle.SetProgress(_Total, _Total);
                    ReleaseHandle();
                }
                else
                {
                    _Handle.SetProgress(_Value, _Total);
                }
            }
        }

        /// <summary>
        /// Step back one 'Step' unit. See the constructor.
        /// </summary>
        public void UnStep()
        {
            _Value -= _Step;

            if(null != _Handle)
            {
                if(_Value < 0)
                {
                    _Handle.SetProgress(0, _Total);
                    ReleaseHandle();
                }
                else
                {
                    _Handle.SetProgress(_Value, _Total);
                }
            }
        }

        /// <summary>
        /// Explicitly change the internal value.
        /// </summary>
        /// <param name="newValue">New value of progress</param>
        public void SetValue(uint newValue)
        {
            if(newValue >= _Total)
            {
                ReleaseHandle();
            }
            else
            {
                _Value = newValue;
                if(null != _Handle)
                {
                    _Handle.SetProgress(_Value, _Total);
                }
            }
        }

        /// <summary>
        /// Move Value to Maximum and cleanup the progress indicator.
        /// </summary>
        public void Finish()
        {
            if(_Handle != null)
            {
                _Handle.SetProgress(_Value, _Total);
                ReleaseHandle();
            }
        }
    }


    /// <summary>
    /// Feedback Handles are used by the concrete class to implement 
    /// user visible feedback however the user interface sees fit.
    /// </summary>
    public abstract class ProgressFeedbackHandle
    {
        public abstract void SetProgress(uint currentValue, uint totalValue);
        public abstract void SetMessage(string message);
    }

    /// <summary>
    /// The abstract factory is set on the manager (also a factory) to hand
    /// out new progress feedback handles. These will be handed out to new instances
    /// of the feedback info classes.
    /// </summary>
    public abstract class FeedbackHandleFactory
    {
        public abstract ProgressFeedbackHandle CreateProgressFeedback(string title);
        public abstract void ReleaseProgressFeedback(ProgressFeedbackHandle handle);
    }

    /// <summary>

    /// Feedback manager is a singleton that is the root of the feedback system. It 
    /// is a composite factory pattern but only one can be active at a time. Access
    /// the active manager with the Instance member. To register your user interface
    /// feedback factory use the SetFactory() method. 
    /// 
    /// New concrete feedback classes can be implemented by talking to the manager.
    /// </summary>
    public class FeedbackManager : FeedbackHandleFactory
    {
        private FeedbackHandleFactory _Factory;
        private static FeedbackManager _Instance;

        private FeedbackManager()
        {
        }

        /// <summary>
        /// Access the global instance of the feedback manager.
        /// </summary>
        public static FeedbackManager Instance {
            get {
                if(_Instance == null)
                {
                    _Instance = new FeedbackManager();
                }
                return _Instance;
            }
        }

        /// <summary>
        /// Set the internal factory. This class acts as a proxy container
        /// for that factory.
        /// </summary>
        /// <param name="factory">Factory to hand out feedback handles</param>
        public void SetFactory(FeedbackHandleFactory factory)
        {
            _Factory = factory;
        }

        /// <summary>
        /// Create a new progress feedback handles for talking to the user interface.
        /// </summary>
        /// <param name="title">User-visible title of the feedback</param>
        /// <returns>New feedback handle</returns>
        public override ProgressFeedbackHandle CreateProgressFeedback(string title)
        {
            CheckFactory();
            return _Factory.CreateProgressFeedback(title);
        }

        /// <summary>
        /// Release a progress feedback handle to the user interface.
        /// </summary>
        /// <param name="handle">Handle that was created with CreateProgressFeedback() on the manager</param>
        public override void ReleaseProgressFeedback(ProgressFeedbackHandle handle)
        {
            CheckFactory();
            _Factory.ReleaseProgressFeedback(handle);
        }

        // Check internal state.
        private void CheckFactory()
        {
            if(_Factory == null)
            {
                //throw new Exception("FeedbackManager: no 
                //factory implementation set");

                // Let's set a null factory instead of throwing an 
                // exception.
                SetFactory(new NullFeedbackHandleFactory()); 
            }
        }
    }

        /// <summary>
    /// The default class in case you try to use the ProgressInfo without 
    /// setting a factory, which seems to happen for certain calls within STF 
    /// when running outside STFRunner.
    /// </summary>
    public class NullProgressFeedbackHandle : ProgressFeedbackHandle
    {
        public override void SetProgress(uint currentValue, uint totalValue)
        {
        }

        public override void SetMessage(string message)
        {
        }
    }

    /// <summary>
    /// The null factory for handing out null feedback handles. Does nothing.
    /// </summary>
    public class NullFeedbackHandleFactory : FeedbackHandleFactory
    {
        public override ProgressFeedbackHandle CreateProgressFeedback(string title)
        {
            return new NullProgressFeedbackHandle();
        }

        public override void ReleaseProgressFeedback(ProgressFeedbackHandle handle)
        {
        }
    }


}



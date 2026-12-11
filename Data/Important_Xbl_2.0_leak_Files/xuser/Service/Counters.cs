using System;
using System.Diagnostics;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.ServiceModel.Description;
using System.ServiceModel.Dispatcher;

using xonline.common.mgmt;
using xonline.common.exceptions;
using xonline.common.service;

namespace xonline.xuser.service
{
    public class CounterInvoker : IOperationInvoker
    {
        private IOperationInvoker _innerInvoker;
        private Counter _counter;

        public CounterInvoker(IOperationInvoker innerInvoker, Counter counter)
        {
            _innerInvoker = innerInvoker;
            _counter      = counter;
        }

        public object[] AllocateInputs() {
            return _innerInvoker.AllocateInputs();
        }

        public object Invoke(object instance, object[] inputs, out object[] outputs)
        {
            HResult hr = HResult.S_OK;
            XomRequestTimeElapsed elapsedTime = _counter.Start();
  
            try {
                return _innerInvoker.Invoke(instance, inputs, out outputs);
            }

            catch (Exception e) {
                hr = XblException.GetHResult(e);
                throw;
            }

            finally {
                _counter.End(elapsedTime.TimeElapsed * 1000, hr);
            }
        }

        public IAsyncResult InvokeBegin(object instance, object[] inputs, AsyncCallback callback, object state) {
            return _innerInvoker.InvokeBegin(instance, inputs, callback, state);
        }


        public object InvokeEnd(object instance, out object[] outputs, IAsyncResult result) {
            return _innerInvoker.InvokeEnd(instance, out outputs, result);
        }

        public bool IsSynchronous {
            get { return _innerInvoker.IsSynchronous; }
        }
    }

    public class CounterOperationBehavior : IOperationBehavior
    {
        private string _counterName;

        public CounterOperationBehavior(string counterName) {
            _counterName = counterName;
        }

        public void AddBindingParameters(OperationDescription operationDescription, BindingParameterCollection bindingParameters) {
            return;
        }

        public void ApplyClientBehavior(OperationDescription operationDescription, ClientOperation clientOperation) {
            throw new NotImplementedException();
        }

        public void ApplyDispatchBehavior(OperationDescription operationDescription, DispatchOperation dispatchOperation)
        {
            dispatchOperation.Invoker = new CounterInvoker(
                dispatchOperation.Invoker, Counter.Counters[_counterName]
            );
        }

        public void Validate(OperationDescription operationDescription) {
            return;
        }
    }
    
    public class CounterServiceBehavior : IServiceBehavior
    {
        public void  AddBindingParameters(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase, System.Collections.ObjectModel.Collection<ServiceEndpoint> endpoints, BindingParameterCollection bindingParameters) {
 	        return;
        }

        public void  ApplyDispatchBehavior(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase)
        {
            XomPerformanceCounterCategory.InitPerfCtrs();

            foreach (ServiceEndpoint endpoint in serviceDescription.Endpoints)
            {
                foreach (OperationDescription operation in endpoint.Contract.Operations) {
                    if (! operation.Behaviors.Contains(typeof(CounterOperationBehavior))) {
                        string counterName = endpoint.Address.Uri.AbsolutePath + "/" + operation.SyncMethod.Name;
                        operation.Behaviors.Add(new CounterOperationBehavior(Counter.GetInstanceName(counterName)));
                    }
                }
            }
        }

        public void  Validate(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase) {
 	        return;
        }
    }
    

    [XomComponentPerformanceCounterCategoryAttr( "XRL" , "Xbox Live Common Per-XRL Counters" )]
    public class Counter : XomPerformanceCounterCategory
    {
        // Publicly visible static instance
        static public Counter Counters = new Counter();

        // Public visible getter
        public Counter this[string instance] {
            get {
                return (Counter) GetInstance(instance);
            }
        }

        public XomRequestTimeElapsed Start()
        {
            XomRequestTimeElapsed timeElapsed = new XomRequestTimeElapsed();

            RequestsInProgress.Increment();
            Counters.RequestsInProgress.Increment();

            return timeElapsed;
        }

        public void End(long timeElapsed, HResult hr) 
        {
            RequestsInProgress.Decrement();
            TotalRequests.Increment();
            RequestsPerSec.Increment();
            FailuresPercentageBase.Increment();
            AverageExecutionTime.IncrementBy(timeElapsed);
            AverageExecutionTimeBase.Increment();

            // if there was a failure then  count  that

            if (hr.IsFailure()) {
                FailuresPerSecond.Increment();
                FailuresTotal.Increment();
                FailuresPercentage.Increment();
            }

            // if we are not counting the _total counter
            // then recurse (sort of) and count that too

            if (Counters != this) Counters.End(timeElapsed, hr);
        }


        public static string GetInstanceName(string s)
        {
            // 1. "/" are bad in instance names
            // 2. instance must be <= 127 chars
            // 3. query strings are bad in instance names
            string instanceName = s.Replace('/', '\\');

            if (instanceName.Length > 127) {
                instanceName = instanceName.Substring(0, 127);
            }

            return instanceName;
        }


        [XomPerformanceCounterAttr("Requests, Total", "Total number of requests", PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter TotalRequests;

        [XomPerformanceCounterAttr("Requests, In Progress", "Number of requests in progress", PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter RequestsInProgress;
        
        [XomPerformanceCounterAttr("Requests, Per Sec", "Number of requests completed per second", PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter RequestsPerSec;

        [XomPerformanceCounterAttr("Requests, Avg. Execution Time (in ms)", "Average request execution time in the current AppDomain (in ms)", PerformanceCounterType.AverageTimer32)]
        public PerformanceCounter AverageExecutionTime;

        [XomPerformanceCounterAttr("Requests, Avg. Execution Time Base", "Base for the average request execution time in the current AppDomain", PerformanceCounterType.AverageBase)]
        public PerformanceCounter AverageExecutionTimeBase;

        [XomPerformanceCounterAttr("Failures, Per Sec", "Number of failures per second", PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter FailuresPerSecond;

        [XomPerformanceCounterAttr("Failures, Total", "Total number of failures", PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter FailuresTotal;

        [XomPerformanceCounterAttr("Failures, Percentage", "Request failure percentage", PerformanceCounterType.SampleFraction)]
        public PerformanceCounter FailuresPercentage;

        [XomPerformanceCounterAttr("Failures, Percentage Base", "Base for the request failure percentage", PerformanceCounterType.SampleBase)]
        public PerformanceCounter FailuresPercentageBase;
    }
}

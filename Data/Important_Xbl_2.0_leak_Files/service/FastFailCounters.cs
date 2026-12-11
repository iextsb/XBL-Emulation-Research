/* FastFail using the thread throttling approach - Performance Counter Support
 * ----------------------------------------------------------------------------
 * BRIEF OVERVIEW:
 * Performance counters will act as the basis for relaying run-time information
 * to external monitoring system (MOM more than likely).
 *
 * FULL OVERVIEW:
 * see: http://xblwiki/default.aspx/XboxLive/FastFailThreadsPerResource.html
 *
 * USAGE OVERVIEW:
 * The FastFailResourceCategory class needs to be extended in order to get
 * performance counting working for the new resource.  The extended class must
 * do the following:
 *
 *  1. decorated with XomPerformanceCounterCategoryAttr attribute.
 *  2. create public static field of its own type (Counters is a good name,
 *     but it can be named anything).
 *  3. your default constructor must pass the name of the resource to the
 *     base constructor.
 *
 * Refer to FastFailSafeNpdbPerformanceCategory, it only does the 3 things
 * listed above.
 *
 * As convention the category name should be FastFail_[resourceName]
 *
 * current owner: jojohn
 */

namespace xonline.common.service {
   using System;
   using System.Collections.Generic;
   using System.Diagnostics;

   using xonline.common.mgmt;

    [XomPerformanceCounterCategoryAttr( "FastFail: SafeNPDB", "FastFail safe npdb resource", true )]
   public class FastFailSafeNpdbPerformanceCategory : FastFailPerformanceCategory {
      public FastFailSafeNpdbPerformanceCategory()
         : base("SafeNPDB") { }

      public static FastFailSafeNpdbPerformanceCategory Counters = new FastFailSafeNpdbPerformanceCategory();
   }

   public class FastFailPerformanceCategory : XomPerformanceCounterCategory {
      public static FastFailPerformanceCategory GetPerformanceCategory(string resourceName) {
         if (null == resourceName)
            throw new ArgumentNullException("resourceName");
         
         resourceName = resourceName.ToLower();

         if (resourceCategoryLookup.ContainsKey(resourceName))
            return resourceCategoryLookup[resourceName];

         Xom.NtEvent(XEvent.Id.FAST_FAIL_MISSING_COUNTERS,
            "FastFail - " + resourceName + " - " +
            "failed to locate performance counter category."
         );

         return null;
      }

      public FastFailPerformanceCategory(string resourceName) {
         if (null == resourceName)
            throw new ArgumentNullException("resourceName");

         this.resourceName = resourceName.ToLower();
         resourceCategoryLookup[this.resourceName] = this;
      }

      public FastFailPerformanceCategory this[string component] {
         get {
            if (null == component)
               throw new ArgumentNullException("component");

            return (FastFailPerformanceCategory)GetInstance(component);
         }
      }

      public string ResourceName {
         get { return resourceName; }
      }

      [XomPerformanceCounterAttr(
         "Threads, Threshold",
         "Thread threshold on threads for this resource",
         PerformanceCounterType.NumberOfItems32)]
      public PerformanceCounter ThreadThreshold;

      [XomPerformanceCounterAttr(
         "Threads, Percent Utilization",
         "Percentage of threads used for resource",
         PerformanceCounterType.RawFraction)]
      public PerformanceCounter ThreadUtilization;

      [XomPerformanceCounterAttr(
         "Threads, Percent Utilization Base",
         "Percentage of threads used for resource base",
         PerformanceCounterType.RawBase)]
      public PerformanceCounter ThreadUtilizationBase;

      [XomPerformanceCounterAttr(
         "Denial, Per Second",
         "Number of fast fail denied access to this resources per second",
         PerformanceCounterType.RateOfCountsPerSecond32)]
      public PerformanceCounter DenialRate;

      [XomPerformanceCounterAttr(
         "Denial, Total",
         "Totoal number of fast fail denied access to this resource",
         PerformanceCounterType.NumberOfItems64)]
      public PerformanceCounter DenialCount;

      [XomPerformanceCounterAttr(
         "Failure, Per Second",
         "Number of fast fail denied access to this resources per second",
         PerformanceCounterType.RateOfCountsPerSecond32)]
      public PerformanceCounter FailureRate;

      [XomPerformanceCounterAttr(
         "Failure, Total",
         "Total number of fast fail denied access to this resource",
         PerformanceCounterType.NumberOfItems64)]
      public PerformanceCounter FailureCount;

      [XomPerformanceCounterAttr(
         "Timeout, Per Second",
         "Number of timeouts occurring while accessing resources per second",
         PerformanceCounterType.RateOfCountsPerSecond32)]
      public PerformanceCounter TimeoutRate;

      [XomPerformanceCounterAttr(
         "Timeout, Total",
         "Total number of timeouts occurring while accessing the resource",
         PerformanceCounterType.NumberOfItems64)]
      public PerformanceCounter TimeoutCount;

      [XomPerformanceCounterAttr(
         "Request, Avr. Response Time",
         "Average request execution time for resource in (ms)",
         PerformanceCounterType.AverageTimer32)]
      public PerformanceCounter AverageResponse;

      [XomPerformanceCounterAttr(
         "Request, Avr. Response Time Base",
         "Base for the average request execution time for resource",
         PerformanceCounterType.AverageBase)]
      public PerformanceCounter AverageResponseBase;


      private string resourceName;
      private static Dictionary<string, FastFailPerformanceCategory> resourceCategoryLookup = new Dictionary<string, FastFailPerformanceCategory>();
   }

   #region FastFailResourceTracker Performance Counter Methods
   public partial class FastFailResource {
      private void AdjustEventCounters(DateTime start, DateTime end, FastFailResult result) {
         if (null != globalPerformance) {
            TimeSpan Span = end - start;

            globalPerformance.AverageResponse.IncrementBy(Span.Ticks);
            globalPerformance.AverageResponseBase.Increment();

            instancedPerformance.AverageResponse.IncrementBy(Span.Ticks);
            instancedPerformance.AverageResponseBase.Increment();

            switch (result) {
               case FastFailResult.Timeout:
                  globalPerformance.TimeoutRate.Increment();
                  globalPerformance.TimeoutCount.Increment();

                  instancedPerformance.TimeoutRate.Increment();
                  instancedPerformance.TimeoutCount.Increment();
                  break;
               case FastFailResult.Failure:
                  globalPerformance.FailureRate.Increment();
                  globalPerformance.FailureCount.Increment();

                  instancedPerformance.FailureRate.Increment();
                  instancedPerformance.FailureCount.Increment();
                  break;
            }
         }
      }

      private void IncrementDenialCounter() {
         if (null != globalPerformance) {
            globalPerformance.DenialRate.Increment();
            globalPerformance.DenialCount.Increment();

            instancedPerformance.DenialRate.Increment();
            instancedPerformance.DenialCount.Increment();
         }
      }

      private void IncrementThreadCounter() {
         if (null != globalPerformance) {
            globalPerformance.ThreadUtilization.Increment();

            instancedPerformance.ThreadUtilization.Increment();
         }
      }

      private void DecrementThreadCounter() {
         if (null != globalPerformance) {
            globalPerformance.ThreadUtilization.Decrement();

            instancedPerformance.ThreadUtilization.Decrement();
         }
      }

      private void ChangeUtilizationDenominator(uint denominator) {
         if (null != instancedPerformance) {
            instancedPerformance.ThreadThreshold.RawValue = denominator;

            instancedPerformance.ThreadUtilizationBase.RawValue = denominator;
         }
      }
   }
   #endregion
}

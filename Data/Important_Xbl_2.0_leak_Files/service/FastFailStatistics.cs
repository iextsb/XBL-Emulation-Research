/* FastFail using the thread throttling approach - Performance Counter Support
 * ----------------------------------------------------------------------------
 * BRIEF OVERVIEW:
 * Statistics act as the basis for driving the throttling functions.
 * The values exposed represent the captured values across a sliding window of
 * time.
 * 
 * FULL OVERVIEW:
 * see: http://xblwiki/default.aspx/XboxLive/FastFailThreadsPerResource.html
 * 
 * current owner: jojohn
 */

namespace xonline.common.service {
   using System;
    using System.Collections.Generic;
    using System.Text;

    using xonline.common.config;

   public enum FastFailResult : uint {
      Success = 0,
      Timeout = 1,
      Failure = 2
   }

   public class FastFailClock {
      public static FastFailClock Clock = new FastFailClock();

      public virtual DateTime Now {
         get { return DateTime.UtcNow; }
      }
   }

   public class FastFailFeature {
      public const uint DefaultBucketCount = 8;

      public static uint BucketCount {
         get {
            if (!_bucketCount.HasValue) {
               try { 
                  _bucketCount = Config.GetUIntSetting(Setting.fastfail_bucketCount);

                  if (_bucketCount < 1) {
                     _bucketCount = DefaultBucketCount;

                     throw new ArgumentException(
                        "npdb bucket count setting must be at least 1",
                        Setting.fastfail_bucketCount);
                  }
               }
               catch (ApplicationException) {
                  //Setting missing
                  _bucketCount = DefaultBucketCount;
               }
               catch (Exception) {
                  _bucketCount = DefaultBucketCount;
                  throw;
               }
            }

            return _bucketCount.Value;
         }
         set {
            if (value == 0)
               throw new ArgumentException("bucket size must be larger than 0.");

            _bucketCount = value;
         }
      }

      private struct Event {
         public Event(DateTime startTime, DateTime endTime) {
            if (startTime > endTime)
               throw new ArgumentException("startTime is greater than endTime");

            this.StartTime = startTime;
            this.Duration = endTime - startTime;
         }

         public DateTime StartTime;
         public TimeSpan Duration;
      }

      private struct Accumulator {
         public void AddEvent(Event newEvent) {
            if (0 == this.Count)
               this.FirstEvent = newEvent;

            this.LastEvent = newEvent;
            this.Count++;
            this.AccumulatedDuration += newEvent.Duration;
         }

         public bool SubtractBucket(Bucket bucket) {
            this.Count -= bucket.Count;
            this.AccumulatedDuration -= bucket.AccumulatedDuration;

            return bucket.Count > 0;
         }

         public Event FirstEvent;
         public Event LastEvent;
         public uint Count;
         public TimeSpan AccumulatedDuration;
      }

      private struct Bucket {
         public void AddEvent(Event newEvent) {
            if (0 == this.Count)
               this.FirstEvent = newEvent;

            this.LastEvent = newEvent;
            this.Count++;
            this.AccumulatedDuration += newEvent.Duration;
         }

         public void Clear() {
            Count = 0;
            AccumulatedDuration = TimeSpan.Zero;
         }

         public Event FirstEvent;
         public Event LastEvent;
         public uint Count;
         public TimeSpan AccumulatedDuration;
      }

      public FastFailFeature(uint bucketCount) {
         accumulator = new Accumulator();
         trackingVector = new Bucket[bucketCount];
         activeTracker = 0;
         oldestTracker = 0;
         youngestTracker = 0;
      }

      public FastFailFeature() 
         : this (BucketCount) { }

      #region Exposed Methods
      public void IngestEvent(DateTime start, DateTime end) {
         trackingVector[activeTracker].AddEvent(new Event(start, end));
         accumulator.AddEvent(new Event(start, end));
         youngestTracker = activeTracker;
      }

      public bool ExpireBucket() {
         uint CurrentTracker = activeTracker;
         bool Result = false;

         activeTracker = NextTracker(activeTracker);

         if (accumulator.SubtractBucket(trackingVector[activeTracker])) {
            trackingVector[activeTracker].Clear();
            oldestTracker = NextTracker(oldestTracker);
            Result = true;
         }

         accumulator.FirstEvent = trackingVector[oldestTracker].FirstEvent;
         accumulator.LastEvent = trackingVector[youngestTracker].LastEvent;

         return Result;
      }

      public override string ToString() {
         StringBuilder Result = new StringBuilder();

         Result.AppendLine("Count = " + Count.ToString());
         Result.AppendLine("AccumulatedDuration = " + AccumulatedDuration.ToString());
         Result.AppendLine("AverageDuration = " + AverageDuration.ToString());
         Result.AppendLine("Rate = " + Rate.ToString());
         Result.AppendLine("LowBiasedRate = " + LowBiasedRate.ToString());
         Result.AppendLine("HighBiasedRate = " + HighBiasedRate.ToString());

         return Result.ToString();
      }
      #endregion

      #region Private Helper Methods
      private uint NextTracker(uint current) {
         return (current + 1) % Buckets;
      }
      #endregion

      #region Properties
      public KeyValuePair<DateTime, TimeSpan> FirstEvent {
         get { return new KeyValuePair<DateTime, TimeSpan>(accumulator.FirstEvent.StartTime, accumulator.FirstEvent.Duration); }
      }

      public KeyValuePair<DateTime, TimeSpan> LastEvent {
         get { return new KeyValuePair<DateTime, TimeSpan>(accumulator.LastEvent.StartTime, accumulator.LastEvent.Duration); }
      }

      public float AccumulatedDuration {
         get { return (float)accumulator.AccumulatedDuration.TotalSeconds; }
      }

      public float Count {
         get { return accumulator.Count; }
      }

      public uint Buckets {
         get { return (uint)trackingVector.Length; }
      }

      public float AverageDuration {
         get { return Count != 0 ? AccumulatedDuration / Count : 0; }
      }

      public float Rate {
         get { return Count != 0 ? Count / AccumulatedDuration : 0; }
      }

      public float LowBiasedRate {
         get { return Count != 0 ? Count / (float)(FastFailClock.Clock.Now - FirstEvent.Key).TotalSeconds : 0; }
      }

      public float HighBiasedRate {
         get { return Count != 0 ? Count / (float)(LastEvent.Key - FirstEvent.Key + LastEvent.Value).TotalSeconds : 0; }
      }
      #endregion

      private static uint? _bucketCount = null;
      private Accumulator accumulator;
      private Bucket[] trackingVector;
      private uint activeTracker;
      private uint oldestTracker;
      private uint youngestTracker;
   }

   public class FastFailFeatureAggregation {
      public FastFailFeatureAggregation() {
         bucketCount       = FastFailFeature.BucketCount;
         allRequests       = new FastFailFeature(bucketCount);
         successfulResults = new FastFailFeature(bucketCount);
         failedRequests    = new FastFailFeature(bucketCount);
         timedoutRequests  = new FastFailFeature(bucketCount);
         ingestionLock     = new object();
      }

      public void IngestEvent(DateTime start, DateTime end, FastFailResult result) {
         lock (ingestionLock) {
            allRequests.IngestEvent(start, end);

            switch (result) {
               case FastFailResult.Timeout:
                  timedoutRequests.IngestEvent(start, end);
                  break;
               case FastFailResult.Failure:
                  failedRequests.IngestEvent(start, end);
                  break;
               default:
                  successfulResults.IngestEvent(start, end);
                  break;
            }
         }
      }

      // Caller responsible for locking this (FastFailStatistics does this)
      public bool ExpireBuckets() {
         return
            allRequests.ExpireBucket() |
            successfulResults.ExpireBucket() |
            failedRequests.ExpireBucket() |
            timedoutRequests.ExpireBucket();
      }

      #region Properties
      public FastFailFeature AllRequests {
         get { return allRequests; }
      }

      public FastFailFeature SuccessfulRequests {
         get { return successfulResults; }
      }

      public FastFailFeature FailedRequests {
         get { return failedRequests; }
      }

      public FastFailFeature TimedoutRequests {
         get { return timedoutRequests; }
      }

      public uint BucketCount {
         get { return bucketCount; }
      }

      public float SuccessRatio {
         get { return allRequests.Count > 0 ? successfulResults.Count / allRequests.Count : 1.0f; }
      }

      public float FailureRatio {
         get { return allRequests.Count > 0 ? failedRequests.Count / allRequests.Count : 0.0f; }
      }

      public float TimeoutRatio {
         get { return allRequests.Count > 0 ? timedoutRequests.Count / allRequests.Count : 0.0f; }
      }
      #endregion

      private FastFailFeature allRequests;
      private FastFailFeature successfulResults;
      private FastFailFeature failedRequests;
      private FastFailFeature timedoutRequests;
      private uint bucketCount;
      private object ingestionLock;
   }

   public class FastFailStatistics {
      public FastFailStatistics(FastFailResourceConfig configuration) {
         if (null == configuration)
            throw new ArgumentNullException("configuration");

         if (configuration.CaptureTimeWindow.TotalSeconds < 1)
            throw new ArgumentException("capture window must be at least 1 second", "configuration.CaptureTimeWindow");

         this.captureTimeWindow = configuration.CaptureTimeWindow;
         this.captureExpirationMark = null;
         this.aggregatedFeatures = new FastFailFeatureAggregation();
         this.ingestionLock = new object();
      }

      public bool AdvanceWindow() {
         DateTime CurrentTick = FastFailClock.Clock.Now;
         bool StatisticsChange = false;

         if (CaptureExpirationMark <= CurrentTick) {
            TimeSpan Delta;
            uint Count;

            Delta = CurrentTick - CaptureExpirationMark;
            Count = (uint)(Delta.TotalSeconds / ExpirationPeriod.TotalSeconds) + 1;
            CaptureExpirationMark += TimeSpan.FromSeconds(ExpirationPeriod.TotalSeconds * Count);

            for (int c = 0; c < Math.Min(aggregatedFeatures.BucketCount, Count); c++)
               StatisticsChange |= aggregatedFeatures.ExpireBuckets();
         }

         return StatisticsChange;
      }

      #region Properties
      private DateTime CaptureExpirationMark {
         get {
            if (!captureExpirationMark.HasValue)
               captureExpirationMark = FastFailClock.Clock.Now + ExpirationPeriod;

            return captureExpirationMark.Value;
         }
         set { captureExpirationMark = value; }
      }

      public TimeSpan ExpirationPeriod {
         get { return TimeSpan.FromSeconds(captureTimeWindow.TotalSeconds / aggregatedFeatures.BucketCount); }
      }

      public FastFailFeatureAggregation AggregatedFeatures {
         get { return aggregatedFeatures; }
      }

      public TimeSpan CaptureTimeWindow {
         get { return captureTimeWindow; }
         set {
            if (value.TotalSeconds < 1)
               throw new ArgumentException("capture window must be at least 1 second", "value");

            captureTimeWindow = value;
            captureExpirationMark = null;
         }
      }

      public object IngestionLock {
         get { return ingestionLock; }
      }
      #endregion

      private TimeSpan captureTimeWindow;
      private DateTime? captureExpirationMark;
      private FastFailFeatureAggregation aggregatedFeatures;
      private object ingestionLock;
   }
}

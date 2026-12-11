using System;
using System.Diagnostics;
using System.Collections;

namespace ServerTestFramework
{
    public class Counters
    {
        // Initialize
        static public void CreateCategory(string _categoryName, string[] counterNames)
        {
            Hashtable _counters     = null;
            
            if(_category.Contains(_categoryName))
            {
                _category.Remove(_categoryName);
            }

            _counters     = new Hashtable(counterNames.Length);
            _category.Add(_categoryName,_counters);
            
            

            // Delete previously created category
            Cleanup(_categoryName);
            
            // Create counter description datastructure
            CounterCreationDataCollection counterCollection = new CounterCreationDataCollection();
            for(int i=0; i < counterNames.Length; i++)
            {
                counterCollection.Add(new CounterCreationData(counterNames[i], counterNames[i], PerformanceCounterType.RateOfCountsPerSecond32));
            }

            // Create category
            PerformanceCounterCategory.Create(_categoryName, _categoryName, PerformanceCounterCategoryType.SingleInstance, counterCollection);

            // Now create the counters and store them in a hashtable for access by counter name
            for(int i=0; i < counterNames.Length; i++)
            {
                PerformanceCounter counter = new PerformanceCounter(_categoryName, counterNames[i], false);
                
                _counters.Add(counterNames[i].ToLower(), counter);
            }
        }

        static public void Increment(string categoryName,string counterName)
        {
            Hashtable _counters     = null;
            if(_category.Contains(categoryName))
            {
                _counters =(Hashtable)_category[categoryName];
            
                if (_counters.Contains(counterName.ToLower()))
                {
                    PerformanceCounter counter = (PerformanceCounter) _counters[counterName.ToLower()];
                    counter.Increment();
                }
                // OK if counter doesn't exist, we'll silently ignore it
            }
            // OK if category doesn't exist, silently ignore
            //else
            //    throw new System.Exception("Invalid category "+categoryName);

        }

        static public void Cleanup(string _categoryName)
        {
            if(PerformanceCounterCategory.Exists(_categoryName))
            {
                PerformanceCounterCategory.Delete(_categoryName);
            }
        }


       // static protected string    _categoryName = null; 
        static protected Hashtable  _category = Hashtable.Synchronized(new Hashtable());
       // static protected Hashtable _counters     = null;
    }
}

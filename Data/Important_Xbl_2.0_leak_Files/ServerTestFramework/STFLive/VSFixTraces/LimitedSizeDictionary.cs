// 
// LimitedSizeDictionary.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// LimitedSizeDictionary class
// Xbox Online Service
//
// This is a useful class for anti-dos request tracking, for when you need to track a 
// bunch of items in a hashtable, but don't want the hashtable to grow indefinitely. Think 
// of an anti-dos hashtable that hashes incoming ip addresses.
// 
// Example of usage (need to implement your own value class)
//
// class TestRecord : ILimitedSizeDictionaryValue<string>
// {
//     public string Key 
//     {
//         get { return _Key; }
//         set { _Key = value; }
//     }
// 
//     public void Init(string key)
//     {
//         _Key = key;
//         _Count = 0;
//     }
// 
//     public int      _Count;
//     public string   _Key;
// 
//     public override string ToString()
//     {
//         return String.Format("({0}, {1})", _Key, _Count);
//     }
// }
// 
// // Sample code snippet, pretty simple
//
// ...
//    LimitedSizeDictionary<string, TestRecord> dict;
//    dict = new LimitedSizeDictionary<string, TestRecord>(100);
//    string ip = "10.192.0.0";
//    TestRecord record = dict.Get(ip);
//    record._Count++;
// ...
//
//
// Author: kgoodier 9/2007
//

using System;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace STF.common.utilities2
{


// -----------------------------------------------------------------------------------
// LimitedSizeDictionary 
// 
// This is a hashtable that will grow up to a certain size, at which point it will start 
// re-purposing existing records. That means records may be removed from the hashtable at 
// any point, but only the least-recently-used ones are repurposed. 
//
// Every single time you call Get, the record is marked as "touched" and moved to the top 
// of the LRU list.
//
// It is not thread safe.
// -----------------------------------------------------------------------------------
[ComVisible(false)]
public class LimitedSizeDictionary<TKey, TValue> 
    where TValue : ILimitedSizeDictionaryValue<TKey>, new()
{

    public LimitedSizeDictionary(
        uint maxSize)
    {
        _MaxSize = maxSize;
        // should we set the initial size of these? seems like no perf difference..
        _Dictionary = new Dictionary<TKey, LinkedListNode<TValue> >(); 
        _LruList = new LinkedList<TValue>();
    }

    public uint MaxSize
    {
        get { return _MaxSize; }
        set { _MaxSize = value; }
    }

    public uint Count
    {
        get { return (uint)_Dictionary.Count; }
    }

    // -------------------------------------------------------------------------------
    // Get - this will lookup a record and return the value. If a record is not found, a 
    // new one will be created or repurposed from the LRU list. 
    //
    // This function is guaranteed to return a valid record.
    //
    // Please remember this is not thread safe.
    // -------------------------------------------------------------------------------
    public TValue Get(TKey key)
    {
        LinkedListNode<TValue> record;
        if (_Dictionary.TryGetValue(key, out record))
        {
            // Found a record. Move position in LRU to the top
            _LruList.Remove(record);
            _LruList.AddFirst(record);
        }
        else
        {
            // No record found. Room to grow?
            if (_Dictionary.Count < _MaxSize)
            {
                // Create a new record.
                TValue val = new TValue();
                val.Init(key);
                record = new LinkedListNode<TValue>(val);

                _Dictionary[key] = record;
                _LruList.AddFirst(record);
            }
            else
            {
                // Repurpose an existing record as long as it isn't in use.
                int numTries = _LruList.Count;
                int currentTries;
                for (currentTries = 0; currentTries < numTries; currentTries++)
                {
                    record = _LruList.Last;
                    Debug.Assert(record != null);
                    Debug.Assert(record.Value != null);
                    _LruList.RemoveLast();
                    _LruList.AddFirst(record);
                    if (record.Value.IsReusable)
                    {
                        break;
                    }
                }
                if (currentTries == numTries)
                {
                    throw new Exception("No records found in LRU that are not in use after trying all " + 
                                        numTries + " records.");
                }

                // Remove old entry from dictionary using old key, and re-init it with the 
                // new key, and then stick it back in the dictionary. Remove then 
                // re-insert immediately to reduce risk of leaking records if Init() 
                // throws.
                _Dictionary.Remove(record.Value.Key);
                _Dictionary[key] = record;
                record.Value.Init(key);
            }
        }

        return record.Value;
    }



    internal bool TryGetWithoutUpdate(TKey key, out TValue val)
    {
        LinkedListNode<TValue> record;
        if (_Dictionary.TryGetValue(key, out record))
        {
            val = record.Value;
            return true;
        }
        val = default(TValue);
        return false;
    }


    public override string ToString()
    {
        StringBuilder sb = new StringBuilder(1000);
        foreach (TValue record in _LruList)
        {
             sb.AppendFormat("Key[{0}], Value[{1}]\n", record.Key, record);
        }
        return sb.ToString();
    }



    private Dictionary<TKey, LinkedListNode<TValue> > _Dictionary;
    private LinkedList<TValue>                        _LruList;
    private uint                                      _MaxSize;
}

// -----------------------------------------------------------------------------------
// ILimitedSizeDictionaryValue 
// 
// Interface for the value supplied to the LimitedSizeDictionary class. Your value must 
// also store the key, and it must support re-initialization for when the record gets 
// re-purposed.
// -----------------------------------------------------------------------------------
[ComVisible(false)]
public interface ILimitedSizeDictionaryValue<TKey>
{
    TKey Key { get; set; }
    bool IsReusable { get; }

    void Init(TKey key);
}



}


using System;
using System.IO;
using System.Globalization;

namespace xonline.common.service
{
    // -----------------------------------------------------------------------------
    // Flow tokens - used to track a session throughout live. This definition should match   
    // the one in xonline.x for native code.
    //
    // See http://xblwiki/default.aspx/XboxLive/FlowTokenDesignSpec.html.
    // -----------------------------------------------------------------------------
    public struct Floken : IEquatable<Floken>, IEquatable<ulong>
    {
        // If this was an internal header, it should go in XOn.cs. But it isn't, and we don't 
        // have a good central place yet, so it's going here.
        public const string XHTTPHDR_FLOWTOKEN = "X-Floken";

        public static Floken None
        {
            get 
            { 
                Floken f = new Floken();
                f._FlowToken = 0;
                return f;
            }
        }

        // Prevent recursion when SGInfo calls XomTrace and it comes back to us (for 
        // instance). No need to use interlocked functions since this is thread static.
        [ThreadStatic]
        private static int s_currentCallDepth = 0;

        public static Floken Current
        {
            get
            {
                try
                {
                    if (++s_currentCallDepth > 1)
                    {
                        return Floken.None;
                    }

                    // @@@ TODO: implement a more generic, pluggable caching / request 
                    // management system.

                    if (AAInfo.IsCached || AAInfo.IsActiveAuthAvailable)
                    {
                        AAInfo aa = AAInfo.Current;
                        if (aa != null)
                        {
                            return aa.FlowToken;
                        }
                        return Floken.None;
                    }

                    if (SGInfo.IsCached)
                    {
                        return SGInfo.Current.FlowToken;
                    }
                    else if (SGInfo.RetrieveSgInfoForFlowToken && SGInfo.IsAvailable)
                    {
                        // This will force an SGInfo lookup
                        try
                        {
                            return SGInfo.Current.FlowToken;
                        }
                        catch (Exception)
                        {
                            // @@@ Trace? Event? Kinda want to keep Xom out of this  
                            // class...
                            return Floken.None;
                        }
                    }
                    else
                    {
                        return Floken.None;
                    }
                    
                }
                catch (Exception)
                {
                    // @@@ TODO: event, trace, something.
                    return Floken.None;
                }
                finally
                {
                    --s_currentCallDepth;
                }
            }
        }

        // Please try to use the provided accessors and operators instead of this
        public ulong FlowToken
        {
            get { return _FlowToken; }
        }

        public bool IsValid
        {
            get { return _FlowToken != 0; }
        }

        // -----------------------------------------------------------------------------
        // Constructor - deserializes floken from a stream
        // -----------------------------------------------------------------------------
        public Floken(BinaryReader br)
        {
            _FlowToken = br.ReadUInt64();
        }

        // -----------------------------------------------------------------------------
        // Constructor - deserializes floken from a hexadecimal string 
        // -----------------------------------------------------------------------------
        public Floken(String s)
        {
            if (String.IsNullOrEmpty(s))
            {
                _FlowToken = 0;
                return;
            }

            if (s.StartsWith("FT", true, CultureInfo.CurrentCulture))
                s = s.Substring(2);
            else if (s.StartsWith("0x", true, CultureInfo.CurrentCulture))
                s = s.Substring(2);

            try
            {
                _FlowToken = UInt64.Parse(s, NumberStyles.HexNumber);
            }
            catch (FormatException)
            {
                // bad client! bad! we don't want to abort the request with an unhandled 
                // exception, though, so carry on.
                _FlowToken = 0;
            }
        }

        // -----------------------------------------------------------------------------
        // Constructor - from a simple ulong. Try not to use this one, k? Flowtokens are 
        // best represented as a Floken, not a ulong.
        // -----------------------------------------------------------------------------
        public Floken(ulong v)
        {
            _FlowToken = v;
        }

        // -----------------------------------------------------------------------------
        // Generates a new random flow token 
        // -----------------------------------------------------------------------------
        public static Floken NewFloken()
        {
            Floken f = new Floken();
            f._FlowToken = Crypto.GetRandomUInt64();
            return f;
        }

        // -----------------------------------------------------------------------------
        // Write - serialize floken to a stream
        // -----------------------------------------------------------------------------
        public void Write(BinaryWriter bw)
        {
            bw.Write(_FlowToken);
        }

        // -----------------------------------------------------------------------------
        // ToString - the one and only way to display a flow token
        // -----------------------------------------------------------------------------
        public override string ToString()
        {
            if (IsValid)
                return "FT" + _FlowToken.ToString("X016");
            else
                return "FT0";
        }

#region Equality overrides
        // {{{
        public override int GetHashCode()
        {
            return _FlowToken.GetHashCode();
        }

        public bool Equals(Floken other)
        {
            return _FlowToken == other._FlowToken;
        }

        public bool Equals(ulong other)
        {
            return _FlowToken == other;
        }

        public override bool Equals(Object obj)
        {
            if (obj == null) return base.Equals(obj);

            if (!(obj is Floken))
                return false;
            else
                return Equals((Floken)obj);
        }

        public static bool operator ==(Floken floken1, Floken floken2)
        {
            return floken1.Equals(floken2);
        }

        public static bool operator !=(Floken floken1, Floken floken2)
        {
            return (!floken1.Equals(floken2));
        }

        // }}}
#endregion

        private ulong _FlowToken;

    }

}


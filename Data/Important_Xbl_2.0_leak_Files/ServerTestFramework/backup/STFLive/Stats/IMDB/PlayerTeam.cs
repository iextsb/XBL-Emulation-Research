using System;
using System.Collections;
using System.Diagnostics;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Stats;
using ServerTestFramework.LiveService.Stats.Util;
using MSRC.Ranking.RankingSystems;
using MSRC.Ranking;
using MSRC.Ranking.Skills;


namespace ServerTestFramework.LiveService.Stats.StatsDBSim
{
    public class statIMDB
    {
		

        public bool IsLess(int i, int j)
        {
            if(i>=j)
                throw new StatsException(HResult.XONLINE_E_STAT_NOT_ENOUGH_PARAMETERS,"NOT_ENOUGH_PARAMETERS");

            return true;
        }

        public void IsBetween0And1(double a)
        {
            if(a<0 || a>1)
                throw new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"NOT_ENOUGH_PARAMETERS");

        }
    }


    /// <summary>
    /// Summary description for PlayerTeam.
    /// </summary>
    public class PlayerTeamIMDB:statIMDB
    {
        public uint         _guiUntier = 0;
        public  Hashtable _playerLbs  = new Hashtable();

        public bool CheckIFUserQulifiesAtt(ulong Userid,long rating,PlayerTeamLb lb)
        {
            bool retval = false;
            if(lb._lbInfo._AllowAttachments)
            {

                lb.Rerank();
                if(lb._rankedEntries.Count<11 || rating >((PlayerTeamLbEntry)lb._rankedEntries[10])._lRating)
                    retval = true;
                else if(rating ==((PlayerTeamLbEntry)lb._rankedEntries[10])._lRating)
                {
                    if(((PlayerTeamLbEntry)lb._rankedEntries[10])._ulUserId==Userid)
                        retval = true;
                }


            }
            return retval;
        }


        public void IsAttrIDValid(ushort id)
        {
            bool valid = false;
            if(id==SpecialAttrib.Rating|| id==SpecialAttrib.Nickname|| id==SpecialAttrib.AttachmentSize)
                valid=true;

           if(!valid && id >64 )
                throw new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"Invalid Attribute id");
        }

        public void ResetUser(uint uiTitleId,uint uiLbId,ulong Userid)
        {

            if(uiLbId==0)
            {
                ArrayList temp = new ArrayList();
                // cleare all leaderboards for this title.
                foreach (TitleLbKey key in _playerLbs.Keys)
                {
                    if(key._uiTitleId==uiTitleId)
                        temp.Add(key);
                }
                foreach (TitleLbKey key in temp)
                    _playerLbs.Remove(key);
				
                return;
            }

            if(Userid==0)
            {
                // cleare all users for the  specified leaderboard
                TitleLbKey key =new TitleLbKey(uiTitleId, uiLbId);
                if(_playerLbs.Contains(key))
                    _playerLbs.Remove(key);
				
                return;
            }


            PlayerTeamLb lb = (PlayerTeamLb) _playerLbs[new TitleLbKey(uiTitleId, uiLbId)];
            if(lb==null)
                throw new StatsException(HResult.XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD,"Invalid Title : "+uiTitleId);

            PlayerTeamLbEntry  PalyerEntry=(PlayerTeamLbEntry)lb._lbEntries[Userid];
            if(PalyerEntry!=null)
            {
                lb._lbEntries.Remove(Userid);
                lb.Rerank();
                for (int i=0; i< lb._rankedEntries.Count;i++)
                {
                    PlayerTeamLbEntry  Palyer=(PlayerTeamLbEntry)lb._rankedEntries[i];
                    if(Palyer._ulUserId==Userid)
                    {
                        lb._rankedEntries.RemoveAt(i);
                        break;
                    }
                }

            }
			
			
        }
        public bool VerifyStatID(uint uiTitleId,uint uiLbId,ulong Userid,short StatId,object val2,byte operation)
        {
            bool retval = false;
            bool found= false;
			
            object val1= null;
            //StatContitions

            PlayerTeamLb lb = (PlayerTeamLb) _playerLbs[new TitleLbKey(uiTitleId, uiLbId)];
            if(lb==null)
                throw new StatsException(HResult.XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD,"Invalid Title : "+uiTitleId);

            PlayerTeamLbEntry  PalyerEntry=(PlayerTeamLbEntry)lb._lbEntries[Userid];
            if(PalyerEntry!=null)
            {
                IsAttrIDValid((ushort)StatId);
                if((ushort)StatId ==SpecialAttrib.Rating)
                {
                    found= true;
                    val1 = (long)PalyerEntry._lRating;
                    if(val2 is long)
                    {
                        switch(operation)
                        {
                            case StatContitions.Equal:
                                if((long)val1==(long)val2)
                                    retval= true;
                                break;
                            case StatContitions.NotEqual:
                                if((long)val1!=(long)val2)
                                    retval= true;
                                break;
                            case StatContitions.Greater:
                                if((long)val1>(long)val2)
                                    retval= true;
                                break;
                            case StatContitions.GreaterOREqual:
                                if((long)val1>=(long)val2)
                                    retval= true;
                                break;
                            case StatContitions.Less:
                                if((long)val1<(long)val2)
                                    retval= true;
                                break;
                            case StatContitions.LessOREqual:
                                if((long)val1<=(long)val2)
                                    retval= true;
                                break;
                            case StatContitions.Exist:
                                retval= true;
                                break;
                        }
						

                    }
                    else
                    {
                        if(operation == StatContitions.NotEqual)
                            retval= true;
							
                    }
					
                }
                else
                {
                    XrlSubAttr temp =(XrlSubAttr) PalyerEntry._stats[StatId];
                    if(temp !=null)
                    {
                        found= true;
                        switch (temp.Info.Type)
                        {
                            case (byte)XrlAttrType.Long:
                                val1 =(int)((XrlAttrUInt)temp.Data).Data;
                                if(val2 is int)
                                {
                                    switch(operation)
                                    {
                                        case StatContitions.Equal:
                                            if((int)val1==(int)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.NotEqual:
                                            if((int)val1!=(int)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.Greater:
                                            if((int)val1>(int)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.GreaterOREqual:
                                            if((int)val1>=(int)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.Less:
                                            if((int)val1<(int)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.LessOREqual:
                                            if((int)val1<=(int)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.Exist:
                                            retval= true;
                                            break;
                                    }

                                }
                                else
                                {
                                    if(operation == StatContitions.NotEqual)
                                        retval= true;
							
                                }

                                break;
                            case (byte)XrlAttrType.LongLong:
                                val1 =(long)((XrlAttrULong)temp.Data).Data;
                                if(val2 is long)
                                {
                                    switch(operation)
                                    {
                                        case StatContitions.Equal:
                                            if((long)val1==(long)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.NotEqual:
                                            if((long)val1!=(long)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.Greater:
                                            if((long)val1>(long)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.GreaterOREqual:
                                            if((long)val1>=(long)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.Less:
                                            if((long)val1<(long)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.LessOREqual:
                                            if((long)val1<=(long)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.Exist:
                                            retval= true;
                                            break;
                                    }
                                }
                                else
                                {
                                    if(operation == StatContitions.NotEqual)
                                        retval= true;
							
                                }
                                break;
                            case (byte)XrlAttrType.Double:
                                val1 =(double)((XrlAttrDouble)temp.Data).Data;
                                if(val2 is double)
                                {
                                    switch(operation)
                                    {
                                        case StatContitions.Equal:
                                            if((double)val1==(double)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.NotEqual:
                                            if((double)val1!=(double)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.Greater:
                                            if((double)val1>(double)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.GreaterOREqual:
                                            if((double)val1>=(double)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.Less:
                                            if((double)val1<(double)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.LessOREqual:
                                            if((double)val1<=(double)val2)
                                                retval= true;
                                            break;
                                        case StatContitions.Exist:
                                            retval= true;
                                            break;
                                    }
                                }
                                else
                                {
                                    if(operation == StatContitions.NotEqual)
                                        retval= true;
							
                                }
                                break;
							
                        }
                    }
                }
            }

            if(!found)
            {
                // if value does not exist in the database it will return true for <, <=, >,>=,NotExist
                //and false for =,!= and exist
                if(operation!=StatContitions.Equal && operation!=StatContitions.NotEqual &&operation!=StatContitions.Exist)
                    retval=true;
            }
			
			
            return retval;
        }

        public void SetUserStats(SetRequestData req)
        {


            if(req.SubAttr.Length ==0)
                throw new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"Zero Attributes ");

            bool HasRating= false;
			
            PlayerTeamLb lb = (PlayerTeamLb) _playerLbs[new TitleLbKey(req.titleId, req.dwLeaderBoardType)];
            if(lb==null)
                throw new StatsException(HResult.XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD,"VALID_TITLE_OR_LEADERBOARD : "+req.titleId);

            // check if the user already exists
            PlayerTeamLbEntry  PalyerEntry=null;
            PalyerEntry=(PlayerTeamLbEntry)lb._lbEntries[req.userPuid];
            if(PalyerEntry==null)
                PalyerEntry= new PlayerTeamLbEntry(req.userPuid);

            if(req.SubAttr.Length>64)
                throw new StatsException(HResult.XONLINE_E_STAT_TOO_MANY_STATS,"Max Allowed stats is 64");

            for(int i=0; i<req.SubAttr.Length ;i++)
            {
                short StatId=0;
                StatId = (short)req.SubAttr[i].Info.ID;
				
                if((ushort)StatId ==SpecialAttrib.Rating)
                {
                    if(req.SubAttr[i].Info.Type != (int)XrlAttrType.LongLong)
                        throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"ratting should be longlong"));	
                    XrlAttrULong rating = (XrlAttrULong)req.SubAttr[i].Data;
                    PalyerEntry._lRating = (long) rating.Data;
                    PalyerEntry._uiUntier=_guiUntier; 
                    HasRating=true;
					
                }
                else if((ushort)StatId ==SpecialAttrib.Nickname)
                {
                    if(req.SubAttr[i].Info.Type != (int)XrlAttrType.String)
                        throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"Nickname should be string"));	
                    XrlAttrString nickname = (XrlAttrString)req.SubAttr[i].Data;
                    PalyerEntry._NickName = nickname.Data;

                }
                else if((ushort)StatId >SpecialAttrib.ReservedEnd)
                {
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"Cannot set attribute"));	
                }
                else
                {
                    if((int)req.SubAttr[i].Info.Type > (int)XrlAttrType.Invalid)
                        throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"Invalid type"));	

                    if((int)req.SubAttr[i].Info.Type != (int)XrlAttrType.None)
                        PalyerEntry._stats[StatId]= req.SubAttr[i] ;
                    else
                    {
                        if(PalyerEntry._stats.Contains(StatId))
                        {
                            PalyerEntry._stats.Remove(StatId);
                        }
                    }
                }
            }
            if(HasRating && lb._lbEntries[req.userPuid]==null)
                lb._rankedEntries.Add(PalyerEntry);

            if(lb._lbEntries[req.userPuid]==null)
                lb._lbEntries[req.userPuid]=PalyerEntry;

            if(CheckIFUserQulifiesAtt(PalyerEntry._ulUserId,PalyerEntry._lRating,lb))
                throw (new StatsException(HResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT,"User Qulafies for attachment"));
	

        }
        public void Max(StatsProcCall Proc,uint uiTitleId)
        {
            ulong Userid=0;
            uint uiLbId=0;
            bool HasRating= false;
            int i=0;
			

            StatParam[] Params =Proc.Params;
            IsLess(i,Params.Length);
            if (Params[i] is StatParamPuid )
            {
                Userid=(ulong)(Params[i++]._data);
				
            }
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"1st params is not users"));

            IsLess(i,Params.Length);
            if (Params[i]._data is Int32)
                uiLbId=(uint)((int)(Params[i]._data));
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"2nd param must be LBID"));
			
            PlayerTeamLb lb = (PlayerTeamLb) _playerLbs[new TitleLbKey(uiTitleId, uiLbId)];
            if(lb==null)
                throw new StatsException(HResult.XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD,"Invalid Title : "+uiTitleId);

            //
            // we increment i by 2 because the stats attributes start at index 7 
            PlayerTeamLbEntry  PalyerEntry=(PlayerTeamLbEntry)lb._lbEntries[Userid];
            if(PalyerEntry==null)
                PalyerEntry= new PlayerTeamLbEntry(Userid);
            i=3;
			
            // Update unitLb's stat using usStatId and val
            for(; (i)<Params.Length  ;i=i+2)
            {
                IsLess(i,Params.Length);
                short StatId=0;
                if(((byte)Params[i]._bParamType)== StatParamTypes.Int16)
                    StatId = (short)Params[i]._data;
                else
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"stats id must be Int16"));
                IsAttrIDValid((ushort)StatId);
                if((ushort)StatId ==SpecialAttrib.Rating)
                {
                    if(((byte)Params[i+1]._bParamType)== StatParamTypes.Int64)
                    {
                        if(PalyerEntry._lRating <(long) Params[i+1]._data)
                        {
                            PalyerEntry._lRating = (long) Params[i+1]._data;
                            PalyerEntry._uiUntier=_guiUntier; 
                            HasRating=true;
                        }
                    }
                    else
                        throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"Rating must be long"));
                }
                else
                {
                    // create a XrlSubAttr and store inmemory db.
                    XrlSubAttr temp = null;
                    if(((byte)Params[i+1]._bParamType)== StatParamTypes.Int32)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(uint)((int)Params[i+1]._data));
                    }
                    else if (((byte)Params[i+1]._bParamType)== StatParamTypes.Int64)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(ulong)((long)Params[i+1]._data));
                    }
                    else if (((byte)Params[i+1]._bParamType)== StatParamTypes.Float)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(double)Params[i+1]._data);
                    }
                    else if (((byte)Params[i+1]._bParamType)== StatParamTypes.Utf8string)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(string)Params[i+1]._data);
                    }
                    else
                        throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"only int32,int64,float,string is allowed"));

                    // first check if attribute is present
                    XrlSubAttr current =(XrlSubAttr)PalyerEntry._stats[StatId];
                    if(current!=null && current.Info.Type == temp.Info.Type)
                    {
                        if(current.Info.Type== (byte)XrlAttrType.Long)
                        {
                            if((int)((XrlAttrUInt)current.Data).Data < (int)((XrlAttrUInt)temp.Data).Data)
                                ((XrlAttrUInt)current.Data).Data = ((XrlAttrUInt)temp.Data).Data;
                        }
                        else if(current.Info.Type== (byte)XrlAttrType.LongLong)
                        {
                            if((long)((XrlAttrULong)current.Data).Data <(long)((XrlAttrULong)temp.Data).Data)
                                ((XrlAttrULong)current.Data).Data = ((XrlAttrULong)temp.Data).Data;
                        }
                        else if(current.Info.Type== (byte)XrlAttrType.Double)
                        {
                            if(((XrlAttrDouble)current.Data).Data < ((XrlAttrDouble)temp.Data).Data)
                                ((XrlAttrDouble)current.Data).Data = ((XrlAttrDouble)temp.Data).Data;
                        }
                    }
                    else
                    {
                        PalyerEntry._stats[StatId]= temp ;
                    }

                }
            }

            if(HasRating && lb._lbEntries[Userid]==null)
                lb._rankedEntries.Add(PalyerEntry);
			
            if(lb._lbEntries[Userid]==null)
                lb._lbEntries[Userid]=PalyerEntry;

            if(CheckIFUserQulifiesAtt(PalyerEntry._ulUserId,PalyerEntry._lRating,lb))
                throw (new StatsException(HResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT,"User Qulafies for attachment"));
	
			
        }

        public void Min(StatsProcCall Proc,uint uiTitleId)
        {
            ulong Userid=0;
            uint uiLbId=0;
            bool HasRating= false;
            int i=0;
			

            StatParam[] Params =Proc.Params;
            IsLess(i,Params.Length);
            if (Params[i] is StatParamPuid )
            {
                Userid=(ulong)(Params[i++]._data);
				
            }
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"1st params is not users"));

            IsLess(i,Params.Length);
            if (Params[i]._data is Int32)
                uiLbId=(uint)((int)(Params[i]._data));
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"2nd param must be LBID"));
			
            PlayerTeamLb lb = (PlayerTeamLb) _playerLbs[new TitleLbKey(uiTitleId, uiLbId)];
            if(lb==null)
                throw new StatsException(HResult.XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD,"Invalid Title : "+uiTitleId);

            //
            // we increment i by 2 because the stats attributes start at index 7 
            PlayerTeamLbEntry  PalyerEntry=(PlayerTeamLbEntry)lb._lbEntries[Userid];
            bool newuser =false;
            if(PalyerEntry==null)
            {
                PalyerEntry= new PlayerTeamLbEntry(Userid);
                newuser=true;
            }
            i=3;
			
            // Update unitLb's stat using usStatId and val
            for(; (i)<Params.Length  ;i=i+2)
            {
                IsLess(i,Params.Length);
                short StatId=0;
                if(((byte)Params[i]._bParamType)== StatParamTypes.Int16)
                    StatId = (short)Params[i]._data;
                else
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"stats id must be Int16"));
                IsAttrIDValid((ushort)StatId);
                if((ushort)StatId ==SpecialAttrib.Rating)
                {
                    if(((byte)Params[i+1]._bParamType)== StatParamTypes.Int64)
                    {
                        if(newuser || PalyerEntry._lRating >(long) Params[i+1]._data)
                        {
                            PalyerEntry._lRating = (long) Params[i+1]._data;
                            PalyerEntry._uiUntier=_guiUntier; 
                            HasRating=true;
                        }
                    }
                    else
                        throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"Rating must be long"));
                }
                else
                {
                    // create a XrlSubAttr and store inmemory db.
                    XrlSubAttr temp = null;
                    if(((byte)Params[i+1]._bParamType)== StatParamTypes.Int32)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(uint)((int)Params[i+1]._data));
                    }
                    else if (((byte)Params[i+1]._bParamType)== StatParamTypes.Int64)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(ulong)((long)Params[i+1]._data));
                    }
                    else if (((byte)Params[i+1]._bParamType)== StatParamTypes.Float)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(double)Params[i+1]._data);
                    }
                    else if (((byte)Params[i+1]._bParamType)== StatParamTypes.Utf8string)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(string)Params[i+1]._data);
                    }
                    else
                        throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"only int32,int64,float,string is allowed"));

                    // first check if attribute is present
                    XrlSubAttr current =(XrlSubAttr)PalyerEntry._stats[StatId];
                    if(current!=null && current.Info.Type == temp.Info.Type)
                    {
                        if(current.Info.Type== (byte)XrlAttrType.Long)
                        {
                            if((int)((XrlAttrUInt)current.Data).Data >(int) ((XrlAttrUInt)temp.Data).Data)
                                ((XrlAttrUInt)current.Data).Data = ((XrlAttrUInt)temp.Data).Data;
                        }
                        else if(current.Info.Type== (byte)XrlAttrType.LongLong)
                        {
                            if((long)((XrlAttrULong)current.Data).Data >(long)((XrlAttrULong)temp.Data).Data)
                                ((XrlAttrULong)current.Data).Data = ((XrlAttrULong)temp.Data).Data;
                        }
                        else if(current.Info.Type== (byte)XrlAttrType.Double)
                        {
                            if(((XrlAttrDouble)current.Data).Data > ((XrlAttrDouble)temp.Data).Data)
                                ((XrlAttrDouble)current.Data).Data = ((XrlAttrDouble)temp.Data).Data;
                        }
                    }
                    else
                    {
                        PalyerEntry._stats[StatId]= temp ;
                    }

                }
            }

            if(HasRating && lb._lbEntries[Userid]==null)
                lb._rankedEntries.Add(PalyerEntry);
			
            if(lb._lbEntries[Userid]==null)
                lb._lbEntries[Userid]=PalyerEntry;

            if(CheckIFUserQulifiesAtt(PalyerEntry._ulUserId,PalyerEntry._lRating,lb))
                throw (new StatsException(HResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT,"User Qulafies for attachment"));
	
			
        }


        public void Replace(StatsProcCall Proc,uint uiTitleId)
        {
            ulong Userid=0;
            uint uiLbId=0;
            bool HasRating= false;
            int i=0;
			

            StatParam[] Params =Proc.Params;
            IsLess(i,Params.Length);
            if (Params[i] is StatParamPuid )
            {
                Userid=(ulong)(Params[i++]._data);
				
            }
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"1st params is not users"));

            IsLess(i,Params.Length);
            if (Params[i]._data is Int32)
                uiLbId=(uint)((int)(Params[i]._data));
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"2nd param must be LBID"));
			
            PlayerTeamLb lb = (PlayerTeamLb) _playerLbs[new TitleLbKey(uiTitleId, uiLbId)];
            if(lb==null)
                throw new StatsException(HResult.XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD,"Invalid Title : "+uiTitleId);

            //
            // we increment i by 2 because the stats attributes start at index 7 
            PlayerTeamLbEntry  PalyerEntry=(PlayerTeamLbEntry)lb._lbEntries[Userid];
            if(PalyerEntry==null)
                PalyerEntry= new PlayerTeamLbEntry(Userid);
            i=3;
			
            // Update unitLb's stat using usStatId and val
            for(; (i)<Params.Length  ;i=i+2)
            {
                IsLess(i,Params.Length);
                short StatId=0;
                if(((byte)Params[i]._bParamType)== StatParamTypes.Int16)
                    StatId = (short)Params[i]._data;
                else
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"stats id must be Int16"));
                IsAttrIDValid((ushort)StatId);
                if((ushort)StatId ==SpecialAttrib.Rating)
                {
                    if(((byte)Params[i+1]._bParamType)== StatParamTypes.Int64)
                    {
                        PalyerEntry._lRating = (long) Params[i+1]._data;
                        PalyerEntry._uiUntier=_guiUntier; 
                        HasRating=true;
                    }
                    else
                        throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"Rating must be long"));
                }
                else
                {
                    // create a XrlSubAttr and store inmemory db.
                    XrlSubAttr temp = null;
                    if(((byte)Params[i+1]._bParamType)== StatParamTypes.Int32)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(uint)((int)Params[i+1]._data));
                    }
                    else if (((byte)Params[i+1]._bParamType)== StatParamTypes.Int64)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(ulong)((long)Params[i+1]._data));
                    }
                    else if (((byte)Params[i+1]._bParamType)== StatParamTypes.Float)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(double)Params[i+1]._data);
                    }
                    else if (((byte)Params[i+1]._bParamType)== StatParamTypes.Utf8string)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(string)Params[i+1]._data);
                    }
                    else
                        throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"only int32,int64,float,string is allowed"));

                    PalyerEntry._stats[StatId]= temp ;
                }
            }

            if(HasRating && lb._lbEntries[Userid]==null)
                lb._rankedEntries.Add(PalyerEntry);
			
            if(lb._lbEntries[Userid]==null)
                lb._lbEntries[Userid]=PalyerEntry;

            if(CheckIFUserQulifiesAtt(PalyerEntry._ulUserId,PalyerEntry._lRating,lb))
                throw (new StatsException(HResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT,"User Qulafies for attachment"));
	
			
        }

        public void Add(StatsProcCall Proc,uint uiTitleId)
        {
            ulong Userid=0;
            uint uiLbId=0;
            bool HasRating= false;
            int i=0;

            StatParam[] Params =Proc.Params;
            IsLess(i,Params.Length);
            if (Params[i] is StatParamPuid )
            {
                Userid=(ulong)(Params[i]._data);
				
            }
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"1st params is not users"));


            IsLess(++i,Params.Length);
            if (Params[i]._data is Int32)
                uiLbId=(uint)((int)(Params[i]._data));
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"2nd param must be LBID"));
			
            PlayerTeamLb lb = (PlayerTeamLb) _playerLbs[new TitleLbKey(uiTitleId, uiLbId)];
            if(lb==null)
                throw new StatsException(HResult.XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD,"Invalid Title : "+uiTitleId);

            //
            // we increment i by 2 because the stats attributes start at index 7 
            PlayerTeamLbEntry  PalyerEntry=(PlayerTeamLbEntry)lb._lbEntries[Userid];
            if(PalyerEntry==null)
                PalyerEntry= new PlayerTeamLbEntry(Userid);
            i=3;
			
            // Update unitLb's stat using usStatId and val
            for(; (i)<Params.Length  ;i=i+2)
            {
                IsLess(i,Params.Length);
                short StatId=0;
                if(((byte)Params[i]._bParamType)== StatParamTypes.Int16)
                    StatId = (short)Params[i]._data;
                else
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"stats id must be Int16"));
                IsAttrIDValid((ushort)StatId);
                if((ushort)StatId ==SpecialAttrib.Rating)
                {
                    if(((byte)Params[i+1]._bParamType)== StatParamTypes.Int64)
                    {
                        PalyerEntry._lRating += (long) Params[i+1]._data;
                        PalyerEntry._uiUntier=_guiUntier; 
                        HasRating=true;
                    }
                    else
                        throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"Rating must be long"));
                }
                else
                {
                    // create a XrlSubAttr and store inmemory db.
                    XrlSubAttr temp = null;
                    if(((byte)Params[i+1]._bParamType)== StatParamTypes.Int32)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(uint)((int)Params[i+1]._data));
                    }
                    else if (((byte)Params[i+1]._bParamType)== StatParamTypes.Int64)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(ulong)((long)Params[i+1]._data));
                    }
                    else if (((byte)Params[i+1]._bParamType)== StatParamTypes.Float)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(double)Params[i+1]._data);
                    }
                    else if (((byte)Params[i+1]._bParamType)== StatParamTypes.Utf8string)
                    {
                        temp= new XrlSubAttr((ushort)StatId,(string)Params[i+1]._data);
                    }
                    else
                        throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"only int32,int64,float,string is allowed"));

                    //PalyerEntry._stats[StatId]= temp ;
					
                    // first check if attribute is present
                    XrlSubAttr current =(XrlSubAttr)PalyerEntry._stats[StatId];

                    if(current!=null && current.Info.Type == temp.Info.Type)
                    {
                        if(current.Info.Type== (byte)XrlAttrType.Long)
                        {
                            ((XrlAttrUInt)current.Data).Data += ((XrlAttrUInt)temp.Data).Data;
                        }
                        else if(current.Info.Type== (byte)XrlAttrType.LongLong)
                        {
                            ((XrlAttrULong)current.Data).Data += ((XrlAttrULong)temp.Data).Data;
                        }
                        else if(current.Info.Type== (byte)XrlAttrType.Double)
                        {
                            ((XrlAttrDouble)current.Data).Data += ((XrlAttrDouble)temp.Data).Data;
                        }
                    }
                    else
                    {
                        PalyerEntry._stats[StatId]= temp ;
                    }

                }
            }

            if(HasRating && lb._lbEntries[Userid]==null)
            {
                lb._rankedEntries.Add(PalyerEntry);
                lb._lbEntries[Userid]=PalyerEntry;
            }

            if(CheckIFUserQulifiesAtt(PalyerEntry._ulUserId,PalyerEntry._lRating,lb))
                throw (new StatsException(HResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT,"User Qulafies for attachment"));
        }

        public void ProcessMuSigmaEx(Hashtable teams,uint uiTitleId,uint uiLbId,double beta,double tau, double drawpp )
        {
            //todo temp constants read from leaderboard info once server side is implemented.
                        
			
            PlayerTeamLb lb = (PlayerTeamLb) _playerLbs[new TitleLbKey(uiTitleId, uiLbId)];
            if(lb==null)
                throw new StatsException(HResult.XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD,"Invalid Title : "+uiTitleId);

            MuSigmaRankingSystem ranksys = new MuSigmaRankingSystem(beta,drawpp,tau);
            Game game = new Game(DateTime.Now);
            IDictionaryEnumerator teamEnum = teams.GetEnumerator();
            while(teamEnum.MoveNext())
            {					
                Team team= (Team)teamEnum.Value;
                game.AddTeam(team);
                for(int i=0;i<team.NumberOfPlayers;i++)
                {
                    double mu=0.0;
                    double sigma=0.0;
                    object rating=null;

                    int player= team.PlayerIDs[i];
                    PlayerTeamLbEntry  PalyerEntry=(PlayerTeamLbEntry)lb._lbEntries[(ulong)player];
                    PlayerSkills playerskill= new PlayerSkills();

                    if(PalyerEntry!=null)
                    {
                        rating= PalyerEntry._lRating;
                        mu		=((XrlAttrDouble)((XrlSubAttr) PalyerEntry._stats[(short)SpecialAttrib.Mu]).Data).Data;
                        sigma	=((XrlAttrDouble) ((XrlSubAttr)PalyerEntry._stats[(short)SpecialAttrib.Sigma]).Data).Data;
						
                    }
                    else
                    {
                        PalyerEntry = new PlayerTeamLbEntry((ulong)player);
                        lb._rankedEntries.Add(PalyerEntry);
                        lb._lbEntries[(ulong)player]=PalyerEntry;
                        mu= (double) 3.0;
                        sigma =(double)1.0;
                    }
                    playerskill.AddSkill(new MuSigmaSkill(mu,sigma),game.Date);
                    ranksys.PlayerSkillsList.AddPlayerSkills(playerskill,player);
                }
            }
            // rank game and update player ratings.
            try
            {
                ranksys.Update(game);
            }
            catch( Exception e)
            {
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,e.ToString()));
            }

            teamEnum.Reset();

            while(teamEnum.MoveNext())
            {
                Team team= (Team)teamEnum.Value;
                for(int i=0;i<team.NumberOfPlayers;i++)
                {
                    int player= team.PlayerIDs[i];
                    MuSigmaSkill skill = (MuSigmaSkill)ranksys.PlayerSkillsList.GetPlayerSkills(player).LatestSkill;
                    PlayerTeamLbEntry  PalyerEntry=(PlayerTeamLbEntry)lb._lbEntries[(ulong)player];
					
                    double fRating= (((skill.Mu - (3*skill.Sigma)) * 50/6) + 1);
                    XrlSubAttr Mutemp=  new XrlSubAttr(SpecialAttrib.Mu,skill.Mu);
                    XrlSubAttr Sigmatemp= new XrlSubAttr(SpecialAttrib.Sigma,skill.Sigma);
					
                    long  normalizedRating = (long)fRating;
                    if (normalizedRating < 1)
                        normalizedRating = 1;
                    if (normalizedRating > 50)
                        normalizedRating = 50;

                    XrlSubAttr Skilltemp= new XrlSubAttr(SpecialAttrib.Skill,(ulong)normalizedRating);


                    PalyerEntry._lRating = (long)(fRating*1000000.0);
                    PalyerEntry._stats[(short)SpecialAttrib.Mu]=Mutemp;
                    PalyerEntry._stats[(short)SpecialAttrib.Sigma]=Sigmatemp;
                    PalyerEntry._stats[(short)SpecialAttrib.Skill]=Skilltemp;

                    if(PalyerEntry._stats.Contains((short)SpecialAttrib.GamesPlayed))
                    {
                        ((XrlAttrULong)((XrlSubAttr)PalyerEntry._stats[(short)SpecialAttrib.GamesPlayed]).Data).Data+=1;
                    }
                    else
                    {
                        XrlSubAttr Gplayed = new XrlSubAttr(SpecialAttrib.GamesPlayed,(ulong)1);
                        PalyerEntry._stats[(short)SpecialAttrib.GamesPlayed]=Gplayed;
                    }
										
                }
            }
        }


        public void ProcessMuSigma(Hashtable teams,uint uiTitleId,uint uiLbId)
        {
            //todo temp constants read from leaderboard info once server side is implemented.
            double beta = 0.5;
            double epsilon=0.1;
            double tau =0.01;
			
            PlayerTeamLb lb = (PlayerTeamLb) _playerLbs[new TitleLbKey(uiTitleId, uiLbId)];
            if(lb==null)
                throw new StatsException(HResult.XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD,"Invalid Title : "+uiTitleId);

            MuSigmaRankingSystem ranksys = new MuSigmaRankingSystem(beta,epsilon,tau);
            Game game = new Game(DateTime.Now);
            IDictionaryEnumerator teamEnum = teams.GetEnumerator();
            while(teamEnum.MoveNext())
            {					
                Team team= (Team)teamEnum.Value;
                game.AddTeam(team);
                for(int i=0;i<team.NumberOfPlayers;i++)
                {
                    double mu=0.0;
                    double sigma=0.0;
                    object rating=null;

                    int player= team.PlayerIDs[i];
                    PlayerTeamLbEntry  PalyerEntry=(PlayerTeamLbEntry)lb._lbEntries[(ulong)player];
                    PlayerSkills playerskill= new PlayerSkills();

                    if(PalyerEntry!=null)
                    {
                        rating= PalyerEntry._lRating;
                        mu		=((XrlAttrDouble)((XrlSubAttr) PalyerEntry._stats[(short)SpecialAttrib.Mu]).Data).Data;
                        sigma	=((XrlAttrDouble) ((XrlSubAttr)PalyerEntry._stats[(short)SpecialAttrib.Sigma]).Data).Data;
						
                    }
                    else
                    {
                        PalyerEntry = new PlayerTeamLbEntry((ulong)player);
                        lb._rankedEntries.Add(PalyerEntry);
                        lb._lbEntries[(ulong)player]=PalyerEntry;
                        mu= (double) 3.0;
                        sigma =(double)1.0;
                    }
                    playerskill.AddSkill(new MuSigmaSkill(mu,sigma),game.Date);
                    ranksys.PlayerSkillsList.AddPlayerSkills(playerskill,player);
                }
            }
            // rank game and update player ratings.
            ranksys.Update(game);

            teamEnum.Reset();

            while(teamEnum.MoveNext())
            {
                Team team= (Team)teamEnum.Value;
                for(int i=0;i<team.NumberOfPlayers;i++)
                {
                    int player= team.PlayerIDs[i];
                    MuSigmaSkill skill = (MuSigmaSkill)ranksys.PlayerSkillsList.GetPlayerSkills(player).LatestSkill;
                    PlayerTeamLbEntry  PalyerEntry=(PlayerTeamLbEntry)lb._lbEntries[(ulong)player];
					
                    double fRating= (((skill.Mu - (3*skill.Sigma)) * 50/6) + 1);
                    XrlSubAttr Mutemp=  new XrlSubAttr(SpecialAttrib.Mu,skill.Mu);
                    XrlSubAttr Sigmatemp= new XrlSubAttr(SpecialAttrib.Sigma,skill.Sigma);
					
                    long  normalizedRating = (long)fRating;
                    if (normalizedRating < 1)
                        normalizedRating = 1;
                    if (normalizedRating > 50)
                        normalizedRating = 50;

                    XrlSubAttr Skilltemp= new XrlSubAttr(SpecialAttrib.Skill,(ulong)normalizedRating);


                    PalyerEntry._lRating = (long)(fRating*1000000.0);
                    PalyerEntry._stats[(short)SpecialAttrib.Mu]=Mutemp;
                    PalyerEntry._stats[(short)SpecialAttrib.Sigma]=Sigmatemp;
                    PalyerEntry._stats[(short)SpecialAttrib.Skill]=Skilltemp;

                    if(PalyerEntry._stats.Contains((short)SpecialAttrib.GamesPlayed))
                    {
                        ((XrlAttrULong)((XrlSubAttr)PalyerEntry._stats[(short)SpecialAttrib.GamesPlayed]).Data).Data+=1;
                    }
                    else
                    {
                        XrlSubAttr Gplayed = new XrlSubAttr(SpecialAttrib.GamesPlayed,(ulong)1);
                        PalyerEntry._stats[(short)SpecialAttrib.GamesPlayed]=Gplayed;
                    }
										
                }
            }
        }

        public void MuSigma(StatsProcCall Proc,uint uiTitleId)
        {

			
            uint uiLbId=0;
            Hashtable teams= new Hashtable();
            Hashtable users= new Hashtable();

            StatParam[] Params =Proc.Params;
            if(Params.Length<2)
               throw new StatsException(HResult.XONLINE_E_STAT_NOT_ENOUGH_PARAMETERS,"NOT_ENOUGH_PARAMETERS");


            if (Params[0]._data is Int32)
                uiLbId=(uint)((int)(Params[0]._data));
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"1st param must be LBID"));
			
			

            for(int i=2; i< Params.Length;i++)
            {
                ulong puid=0;
                int teamid=0;
                int score=0;

                if (Params[i] is StatParamPuid )
                    puid=(ulong)(Params[i]._data);
                else
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST, i+" param is not users"));
                i++;
                IsLess(i,Params.Length);
                if (Params[i]._data is Int32)
                    teamid=((int)(Params[i]._data));
                else
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,i+" param is not teamid"));

                i++;
                IsLess(i,Params.Length);
                if (Params[i]._data is Int32)
                    score=((int)(Params[i]._data));
                else
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"5th param must be score"));

                // populate users hastable
                if(!users.ContainsKey(puid))
                {
                    users[puid]=puid;
                }
                else
                {
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"same user twice"));
                }
                // populate team
                Team team;
                if(teams.ContainsKey(teamid))
                {
                    team = (Team) teams[teamid];
                }
                else
                {
                    team = new Team();
                    teams.Add(teamid,team);

                }
                team.AddPlayer((int)puid,score);
            }

           // if(users.Count<2 || teams.Count<2)
             //   throw new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"MuSigma Procedure should have 2 Unique players and teams"); 

            ProcessMuSigma(teams,uiTitleId,uiLbId);




        }


        public const int   c_playerSkillPartialPlayShift   = 0;
        public const int   c_playerSkillLearningShift      = 16;
        public const int   c_playerSkillFlagsShift         = 48;
        public const int   c_playerSkillFlagPartialPlaySet = 0x0001;
        public const int   c_playerSkillFlagLearningSet    = 0x0002;
        public const double BETA_MIN = 0.25;
        public const double BETA_MAX = 5.0;
        public const double TAU_MIN  = 0.01;
        public const double TAU_MAX  = 0.05;
        public const double DRAW_PROBABILITY_MIN = 0.0;
        public const double DRAW_PROBABILITY_MAX = 0.99;


        public void MuSigmaEx(StatsProcCall Proc,uint uiTitleId)
        {

			
            uint uiLbId=0;
            double beta;
            double tou;
            double drawPP;
            Hashtable teams= new Hashtable();
            Hashtable users= new Hashtable();

            StatParam[] Params =Proc.Params;
            if(Params.Length<4)
                throw new StatsException(HResult.XONLINE_E_STAT_NOT_ENOUGH_PARAMETERS,"NOT_ENOUGH_PARAMETERS");


            if (Params[0]._data is Int32)
                uiLbId=(uint)((int)(Params[0]._data));
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"1st param must be LBID"));

            if (Params[2]._data is double)
            {
                beta=(double)((Params[2]._data));
                if (beta < BETA_MIN || beta> BETA_MAX )
                {
                    throw new StatsException(
                        HResult.XONLINE_E_STAT_BAD_REQUEST,
                        String.Format("Error: Invalid Beta Override value for Title "));
                }

            }
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"1st param must be LBID"));
            if (Params[3]._data is double)
            {
                tou=(double)((Params[3]._data));
                if (tou < TAU_MIN || tou > TAU_MAX )
                {
                    throw new StatsException(
                        HResult.XONLINE_E_STAT_BAD_REQUEST,
                        String.Format("Error: Invalid Tau Override value for Title "));
                }

            }
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"1st param must be LBID"));
            if (Params[4]._data is double)
            {
                drawPP=(double)((Params[4]._data));
                if (drawPP< DRAW_PROBABILITY_MIN  || drawPP > DRAW_PROBABILITY_MAX )
                {
                    throw new StatsException(
                        HResult.XONLINE_E_STAT_BAD_REQUEST,
                        String.Format("Error: Invalid Draw Probability Override value for "));
                }

            }
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"1st param must be LBID"));
			
			

            for(int i=5; i< Params.Length;i++)
            {
                ulong puid=0;
                int teamid=0;
                int score=0;
                Int16 skillLearningFactor   = 100;
                Int16 partialPlayPercentage = 100;

                if (Params[i] is StatParamPuid )
                    puid=(ulong)(Params[i]._data);
                else
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST, i+" param is not users"));
                i++;
                IsLess(i,Params.Length);
                if (Params[i]._data is Int32)
                    teamid=((int)(Params[i]._data));
                else
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,i+" param is not teamid"));

               
                i++;
                IsLess(i,Params.Length);
                if (Params[i]._data is Int32)
                    score=((int)(Params[i]._data));
                else
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"5th param must be score"));

                i++;
                IsLess(i,Params.Length);
                if (Params[i]._bParamType !=StatParamTypes.Null && Params[i]._data is Int64)
                {
                    long playerOverrides =((long)(Params[i]._data));
                    Int16 flags                 = (Int16)((playerOverrides >> c_playerSkillFlagsShift) & 0xFFFF);
                    if (0 != (flags & c_playerSkillFlagPartialPlaySet))
                    {
                        partialPlayPercentage = (Int16)((playerOverrides >> c_playerSkillPartialPlayShift) & 0xFFFF);

                        if ( partialPlayPercentage < 0 ||  partialPlayPercentage >100)
                        {
                            throw new StatsException(
                                HResult.XONLINE_E_STAT_BAD_REQUEST,
                                String.Format("Error: Invalid partial play value for user 0x{0:X16}: {1}.",
                                puid,
                                partialPlayPercentage));
                        }
                    }

                    if (0 != (flags & c_playerSkillFlagLearningSet))
                    {
                        skillLearningFactor = (Int16)((playerOverrides >> c_playerSkillLearningShift) & 0xFFFF);

                        if ( skillLearningFactor<0 || skillLearningFactor >100)
                        {
                            throw new StatsException(
                                HResult.XONLINE_E_STAT_BAD_REQUEST,
                                String.Format("Error: Invalid skill learning factor for user 0x{0:X16}: {1}.",
                                puid,
                                skillLearningFactor));
                        }
                    }

                }
                else if(Params[i]._bParamType !=StatParamTypes.Null)
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"6th param must be partial play flags"));


                // populate users hastable
                if(!users.ContainsKey(puid))
                {
                    users[puid]=puid;
                }
                else
                {
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"same user twice"));
                }
                // populate team
                Team team;
                if(teams.ContainsKey(teamid))
                {
                    team = (Team) teams[teamid];
                }
                else
                {
                    team = new Team();
                    teams.Add(teamid,team);

                }
                team.AddPlayer((int)puid,score,((double)partialPlayPercentage) / 100.0  , ((double)skillLearningFactor) / 100.0);
            }

          //  if(users.Count<2 || teams.Count<2)
          //      throw new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"MuSigma Procedure should have 2 Unique players and teams"); 

            
            ProcessMuSigmaEx(teams,uiTitleId,uiLbId,beta,tou,drawPP);
            




        }


        public void Elo(StatsProcCall Proc,uint uiTitleId)
        {
            ulong[] Userids=new ulong[2];
            uint uiLbId=0;
            double outcome;
            double ma;
            double mb;
            int i=0;

            StatParam[] Params =Proc.Params;
            for(;i<2;i++)
            {
                IsLess(i,Params.Length);
                if (Params[i] is StatParamPuid )
                {
                    Userids[i]=(ulong)(Params[i]._data);
					
                }
                else
                    throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,i+"st params is not users"));
			
                if(Userids[i]<=0)
                    throw (new StatsException(HResult.XONLINE_E_STAT_PERMISSION_DENIED,i+"Puid 0 not allowed"));
            }
			
            IsLess(i,Params.Length);
            if (Params[i]._data is Int32)
                uiLbId=(uint)((int)(Params[i]._data));
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"3nd param must be LBID"));

            i=4;
            IsLess(i,Params.Length);
            if (Params[i]._data is double)
                outcome=((double)(Params[i++]._data));
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"4nd param must be OutCome"));
            IsLess(i,Params.Length);
            if (Params[i]._data is double)
                ma=((double)(Params[i++]._data));
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"4nd param must be Ma"));
			
            IsLess(i,Params.Length);
            if (Params[i]._data is double)
                mb=((double)(Params[i]._data));
            else
                throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"4nd param must be Mb"));
			
            IsBetween0And1(outcome);
            IsBetween0And1(ma);
            IsBetween0And1(mb);
            //calculate the new rating for both users.
            PlayerTeamLb lb = (PlayerTeamLb) _playerLbs[new TitleLbKey(uiTitleId, uiLbId)];
            if(lb==null)
                throw new StatsException(HResult.XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD,"Invalid Title : "+uiTitleId);



            //
            if(Userids[0] ==Userids[1])
                throw new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"userA and B are same"); 

            PlayerTeamLbEntry  PalyerEntry1=(PlayerTeamLbEntry)lb._lbEntries[Userids[0]];
            PlayerTeamLbEntry  PalyerEntry2=(PlayerTeamLbEntry)lb._lbEntries[Userids[1]];
            object rating1=null;
            object rating2=null;


            if(PalyerEntry1!=null)
                rating1= PalyerEntry1._lRating;
            else
            {
                PalyerEntry1= new PlayerTeamLbEntry(Userids[0]);
                lb._rankedEntries.Add(PalyerEntry1);
                lb._lbEntries[Userids[0]]=PalyerEntry1;
            }
            if(PalyerEntry2!=null)
                rating2= PalyerEntry2._lRating;
            else
            {
                PalyerEntry2= new PlayerTeamLbEntry(Userids[1]);
                lb._rankedEntries.Add(PalyerEntry2);
                lb._lbEntries[Userids[1]]=PalyerEntry2;
            }

            lb._lbInfo.CalCulateELO(ref PalyerEntry1._lRating,ref PalyerEntry2._lRating,rating1,rating2,outcome,ma,mb);

            if(CheckIFUserQulifiesAtt(PalyerEntry1._ulUserId,PalyerEntry1._lRating,lb))
                throw (new StatsException(HResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT,"User Qulafies for attachment"));
			
            if(CheckIFUserQulifiesAtt(PalyerEntry2._ulUserId,PalyerEntry2._lRating,lb))
                throw (new StatsException(HResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT,"User Qulafies for attachment"));

        }


        public void ClearallTitle( )
        {
            _playerLbs.Clear();
        }

        public void deleteLeaderboard(uint    uiTitleId,uint    uiLbId)
        {
            TitleLbKey titleLbKey = new TitleLbKey(uiTitleId, uiLbId);
            _playerLbs.Remove(titleLbKey);
        }

        public void CreateLeaderboard(uint    uiTitleId,uint    uiLbId,string  param ,bool AllowAtt,Byte IsTop100)
        {
            TitleLbKey titleLbKey = new TitleLbKey(uiTitleId, uiLbId);
            PlayerTeamLb playerLb =null;
            if(param!=null)
                playerLb =new PlayerTeamLb(uiTitleId, uiLbId, param);
            else
                playerLb =new PlayerTeamLb(uiTitleId,uiLbId,IsTop100);
            playerLb._lbInfo._AllowAttachments =AllowAtt;
            _playerLbs[titleLbKey] = playerLb;
        }
    }

    // TitleLbKey
    public class TitleLbKey
    {
        public uint     _uiTitleId;
        public uint     _uiLbId;
        
        public TitleLbKey(uint uiTitleId, uint uiLbId)
        {
            _uiTitleId = uiTitleId;
            _uiLbId = uiLbId;
        }
        
        // Object.Equals
        public override bool Equals(object obj)
        {
            return (_uiTitleId == ((TitleLbKey)obj)._uiTitleId)
                && (_uiLbId == ((TitleLbKey)obj)._uiLbId);
        }
        
        public override int GetHashCode()
        {
            return (int)(_uiTitleId + _uiLbId);
        }
    }

    public class BaseLB
    {
        public LeaderboardInfo _lbInfo;
        public uint         _uiTitleId;
        public uint         _uiLbId;
        public Hashtable    _lbEntries      = new Hashtable();
        public ArrayList    _rankedEntries  = new ArrayList();

        public BaseLB(uint title, uint lbid)
        {
            _uiTitleId = title;
            _uiLbId = lbid;
        }

        public void Rerank()
        {
            _rankedEntries.Sort();

            //
            if( _lbInfo._IsTop100==(byte)1)
            {
                ArrayList top100results = new ArrayList();

                if(_rankedEntries.Count>100)
                {
                    for(int i=0;i<100;i++)
                    {
                        top100results.Add(_rankedEntries[i]);
                    }
                }
                else
                {
                    for(int i=0;i<_rankedEntries.Count;i++)
                    {
                        top100results.Add(_rankedEntries[i]);
                    }

                }

                _rankedEntries= top100results;
            }

            int iRank = 1;
            foreach(PlayerTeamLbEntry lbEntry in _rankedEntries)
            {
                lbEntry._uiRank = (uint) iRank++;
            }
        }

        public ArrayList GetRankedList()
        {
			
            ArrayList results = new ArrayList();
            Rerank();
            long CurrentRating=-1;
            uint   CurrUntier=0;
            RankedList current= null;
            //PlayerTeamLbEntry

			
            for (int i=0;i<_rankedEntries.Count;i++)
            {
                PlayerTeamLbEntry player =(PlayerTeamLbEntry)_rankedEntries[i];
                if(player._lRating !=CurrentRating || player._uiUntier !=CurrUntier)
                {
                    current=new RankedList(player._lRating);
                    CurrentRating =player._lRating;
                    CurrUntier = player._uiUntier;
                    current._Entries.Add(player);
                    results.Add(current);
                }
                else
                    current._Entries.Add(player);


            }

            return results;

        }
    }
    
    public  class PlayerTeamLb:BaseLB  
    {		
		
	
        public PlayerTeamLb(uint uiTitleId,uint uiLbId, byte Istop100) :base(uiTitleId,uiLbId)
        {
            _lbInfo = new LeaderboardInfo(uiLbId,Istop100);
        }

        public PlayerTeamLb(uint uiTitleId, uint uiLbId, string param) :base(uiTitleId,uiLbId)
        {
            _lbInfo = new LeaderboardInfo(uiLbId, param);
        }

		
    }

	
    public class RankedList
    {
        public ArrayList _Entries= new ArrayList();
        public long Rating;
        public RankedList(long rating)
        {
            Rating=rating;
        }

    }


    public class BaseLBEntry :IComparable
    {
        public ulong        _ulUserId;
        public Hashtable    _stats = new Hashtable();
        public long         _lRating = 0;
        public uint         _uiUntier = 0;
        public uint         _uiRank = uint.MinValue;
        static public uint  _uiUntierSeed = 0;

        public BaseLBEntry(ulong ulUserId)
        {
            _ulUserId=ulUserId;
        }

        // IComparable.CompareTo
        public int CompareTo(object obj)
        {
            // Sort descending by rating               
            int c = ((PlayerTeamLbEntry)obj)._lRating.CompareTo(_lRating);

            // In case of same rating, use _uiUntier to decide. The expected behavior is that who got in first
            // takes precedence.
            if(c == 0)
                c = _uiUntier.CompareTo(((PlayerTeamLbEntry)obj)._uiUntier);

            return c;
        }



    }

    public class PlayerTeamLbEntry : BaseLBEntry
    {
        public byte[]		_AttachmentPath=null;
        public ushort		_AttachmentSize=0;
        public string		_NickName= null;


        public PlayerTeamLbEntry(ulong ulUserId):base(ulUserId)
        {
	
        }

	
		
    }
	
    public class ResetTypes
    {
        public static byte NoReset =0;
        public static byte Weekly =1;
        public static byte monthly=2;
        public static byte bimonthly=3;
        public static byte quarterly=4;
        public static byte SemiAnnually=5;
        public static byte annually=6;

    }
           

    public class LeaderboardInfo
    {
        public string ELOParams;
        public int _ServerIndex=0;
        public   bool			_AllowAttachments=false; 
        public   byte            _IsTeam=0;
        public   byte            _IsArbitration=0;
        public   uint            _uiLbId=0;
        public   bool            _fEloEnabled= false;
        public   float           _fEloE      = 10.0F;
        public   float           _fEloK      = 120.0F;
        public   int             _iEloNew    = 500;
        protected   ELO_C[]         _eloC       = new ELO_C[] { new ELO_C(0, 40) };
        public	Byte				_IsTop100 =0;
        public	int				_LBSize =0;
        public	int				ResetType =0;

        public LeaderboardInfo(uint uiLbId,byte IsTop100)
        {
            _uiLbId     = uiLbId;
            _IsTop100 =IsTop100;
            _LBSize		=100;
        }
        public LeaderboardInfo(uint uiLbId,byte IsTop100,byte RType)
        {
            _uiLbId     = uiLbId;
            _IsTop100 =IsTop100;
            _LBSize		=100;
            ResetType = RType;
        }
					
        public LeaderboardInfo(uint uiLbId, string param)
        {
            _uiLbId     = uiLbId;
            ELOParams=param;
            ParseParameters(param);
        }
        public LeaderboardInfo(uint uiLbId, string param,bool AllowAttachments,byte IsTeam)
        {
            _uiLbId     = uiLbId;
            ELOParams=param;
            ParseParameters(param);
            _AllowAttachments=AllowAttachments;
            _IsTeam=IsTeam;
			
        }

        public LeaderboardInfo(uint uiLbId, string param,byte IsTeam,byte IsArbitration)
        {
            _uiLbId     = uiLbId;
            ELOParams=param;
            ParseParameters(param);
            _IsTeam=IsTeam;
            _IsArbitration=IsArbitration;
        }

        public LeaderboardInfo(uint uiLbId, string param,byte IsTeam,byte IsArbitration,int Serveridx)
        {
            _uiLbId     = uiLbId;
            ELOParams=param;
            ParseParameters(param);
            _IsTeam=IsTeam;
            _IsArbitration=IsArbitration;
            _ServerIndex=Serveridx;
        }

        public long GetElo_C(long lRating)
        {
            // Find the right C for this lRating
            int i;
            for(i=1; i < _eloC.Length; i++)
            {
                if(_eloC[i]._lStartRating > lRating)
                    break;
            }
    
            return _eloC[i-1]._iC;
        }

        protected void ParseParameters(string param)
        {
            // param should contain parameter pairs separated by semi-collons.
            // Ex: ELO_E=10.0;ELO_K=120;ELO_NEW=500;ELO_C=0:40,1000:20,1500:10
            string[] paramPairs = param.Split(new char[]{';'});
    
            foreach(string paramPair in paramPairs)
            {
                if(paramPair.Trim() == String.Empty)
                    continue;
        
                try
                {
                    // Split name and value. 
                    string[] nameAndValue = paramPair.Split(new char[]{'='});
                    string paramName = nameAndValue[0];
                    string paramValue = nameAndValue[1];
            
                    switch(paramName.ToUpper())
                    {
                        case "ELO_E":
                            string temp = Convert.ToString(paramValue);
                            if(temp=="10")
                                _fEloE=10.0F;
                            else
                                _fEloE=(float)Math.E;
                            break;
                
                        case "ELO_K":
                            _fEloK  = Convert.ToSingle(paramValue);
                            break;
                
                        case "ELO_NEW":
                            _iEloNew = Convert.ToInt32(paramValue);
                            break;
                
                        case "ELO_C":
                            ParseEloC(paramValue);
                            break;
                
                        default:
                            throw new Exception("Invalid parameter name");
                    }
                }
                catch(Exception e)
                {
                    throw new Exception("Failed to parse leaderboard parameters. Failed while parsing: "+paramPair+
                        "\nMessage: "+e.Message, e);
                }
            }
        }

        protected void ParseEloC(string eloCvalue)
        {
            // The ELO_C parameter contains an array that maps rating ranges to C constants.
            // Ex: ELO_C=0:40,1000:20,1500:10
            // The example above means that from 0 to 999 C = 40, 1000 to 1499 C = 20 and 1500 ahead C = 10
    
            string[] elocpairs = eloCvalue.Split(new char[]{','});
            _eloC = new ELO_C[elocpairs.Length];
    
            for(int iElocNdx=0; iElocNdx < _eloC.Length; iElocNdx++)
            {
                string[] ratingAndC = elocpairs[iElocNdx].Split(new char[]{':'});
                _eloC[iElocNdx]._lStartRating = Convert.ToInt64(ratingAndC[0]);
                _eloC[iElocNdx]._iC = Convert.ToInt32(ratingAndC[1]);
            }
    
            if(_eloC.Length == 0)
                throw new Exception("ELO_C parameter must contain at least one item.");
    
            Array.Sort(_eloC);
        }

        protected struct ELO_C : IComparable
        {
            public ELO_C(long lStartRating, int iC)
            {
                _lStartRating = lStartRating;
                _iC = iC;
            }
    
            public long     _lStartRating;
            public int      _iC;
    
            // IComparable.CompareTo
            public int CompareTo(object obj)
            {
                return _lStartRating.CompareTo(((ELO_C)obj)._lStartRating);
            }
        }
        public long GetEndofBucket1()
        {
            long temp=0;
            if(_eloC.Length>2)
                temp=_eloC[1]._lStartRating;
            else
                temp=Int32.MaxValue;
            return temp;
        }


        public void CalCulateELO(ref long NewRatingA, ref long NewRatingB,object RatingA, object RatingB, double  dMatchOutcome,double  dC1,double  dC2)
        {
            //ToDO add checks here....

			
            // Get the ratings of both players. If they don't have rating yet, use the Elo_new constant specified in 
            // the leaderboard by the publisher.
            long   lRating1 = RatingA != null ? (long) RatingA : _iEloNew;
            long   lRating2 = RatingB != null ? (long) RatingB : _iEloNew;

            // Calculate the maximum weight of the match from the table provided by the publisher. The table contains
            // weights based on ranges of ratings. We're going to get the weight for both users and use the highest.
            long    lC1 = GetElo_C(lRating1);
            long    lC2 = GetElo_C(lRating2);
            long    lC  = Math.Max(lC1, lC2);

            // Calculate the expected outcome based on the players' ratings.
					
            double dExpectedOutcome1 = 1.0 / (1.0 + Math.Pow(_fEloE,(lRating2 - lRating1)/_fEloK));
            double dExpectedOutcome2 = 1.0 - dExpectedOutcome1;
            // Calculate the deltas. Look, they are symmetric!!!
            long lDelta1 = (long) (lC * (dMatchOutcome - dExpectedOutcome1));
            long lDelta2 = lDelta1 * -1;
            
            // Calculated the new ratings. Apply the new deltas after being modified by C1 and C2 (specified by the 
            // game)
            if(lRating1 <GetEndofBucket1() ||lRating1 <GetEndofBucket1())
            {
                NewRatingA = (long) (lRating1 + (dC1 * lDelta1));
                NewRatingB = (long) (lRating2 + (dC2 * lDelta2));
            }
            else
            {
                if(dC1==dC2)
                {
                    NewRatingA = (long) (lRating1 + (dC1 * lDelta1));
                    NewRatingB = (long) (lRating2 + (dC2 * lDelta2));
                }
                else
                {
                    NewRatingA = (long) (lRating1 + (lDelta1));
                    NewRatingB = (long) (lRating2 + (lDelta2));
                }

            }

        }

    }
        
}

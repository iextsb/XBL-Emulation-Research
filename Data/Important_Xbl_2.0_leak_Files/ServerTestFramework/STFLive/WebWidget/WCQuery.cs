using System;
using System.IO;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Xml;
using System.Web.Services;
using ServerTestFramework;
using ServerTestFramework.Web.Query;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.WebWidget
{
	public class WCQuery : Query
	{
		protected RequestInfo requestInfo = null;

		public WCQuery() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.wcquery))
		{
		}

		public WCQuery(IPEndPoint endpoint)
		{
			Url = "http://" + endpoint.ToString() + "/query/query.asmx";
			requestInfo = new RequestInfo();
		}

		public WCQuery(IPEndPoint endpoint, CertificateEntry certificate)
		{
			Url = "https://" + endpoint.ToString() + "/query/query.asmx";
			this.ClientCertificates.Add(new X509Certificate(certificate.Cert));
		}

		public WCQuery(IPEndPoint endpoint, X509Certificate certificate)
		{
			Url = "https://" + endpoint.ToString() + "/query/query.asmx";
			this.ClientCertificates.Add(certificate);
		}

		public WCQuery(IPEndPoint endpoint, RequestInfo requestInfo)
		{
			Url = "http://" + endpoint.ToString() + "/query/query.asmx";
			this.requestInfo = requestInfo;
		}

		public System.UInt64 WidgetAdd(System.UInt32 titleId, [System.Xml.Serialization.XmlElementAttribute(DataType="base64Binary")] System.Byte[] webId, string gamerTag, string teamName, System.UInt32 datasetId, QueryAttribute[] attributes)
		{
			return Add(titleId,webId,gamerTag,teamName,datasetId,attributes);
		}

		public void WidgetUpdate(System.UInt32 titleId, [System.Xml.Serialization.XmlElementAttribute(DataType="base64Binary")] System.Byte[] webId, string gamerTag, string teamName, System.UInt32 datasetId, System.UInt32 procIndex, QueryAttribute[] attributes)
		{
			Update(titleId,webId,gamerTag,teamName,datasetId,procIndex,attributes);
		}

		public void WidgetUpdateId(System.UInt32 titleId, [System.Xml.Serialization.XmlElementAttribute(DataType="base64Binary")] System.Byte[] webId, string gamerTag, string teamName, System.UInt32 datasetId, System.UInt32 procIndex, System.UInt64 entityId, QueryAttribute[] attributes)
		{
			UpdateId(titleId,webId,gamerTag,teamName,datasetId,procIndex,entityId,attributes);
		}

		public SearchResponse WidgetSearch(System.UInt32 titleId, System.UInt32 datasetId, System.UInt32 procIndex, System.UInt32 page, System.UInt32 resultsPerPage, QueryAttributeSpec[] specs, QueryAttribute[] attributes)
		{
			return Search(titleId,datasetId,procIndex,page,resultsPerPage,specs,attributes);
		}

		public FindFromIdsResponse WidgetFindFromIds(System.UInt32 titleId, System.UInt32 datasetId, System.UInt32 procIndex, QueryAttributeSpec[] specs, System.UInt64[] entityIds)
		{
			return FindFromIds(titleId,datasetId,procIndex,specs,entityIds);
		}

		public void WidgetRemove(System.UInt32 titleId, [System.Xml.Serialization.XmlElementAttribute(DataType="base64Binary")] System.Byte[] webId, string gamerTag, string teamName, System.UInt32 datasetId, System.UInt32 procIndex, QueryAttribute[] attributes)
		{
			Remove(titleId,webId,gamerTag,teamName,datasetId,procIndex,attributes);
		}

		public void WidgetRemoveId(System.UInt32 titleId, [System.Xml.Serialization.XmlElementAttribute(DataType="base64Binary")] System.Byte[] webId, string gamerTag, string teamName, System.UInt32 datasetId, System.UInt64 entityId)
		{
			RemoveId(titleId,webId,gamerTag,teamName,datasetId,entityId);
		}

		public void WidgetSelect(System.UInt32 titleId, [System.Xml.Serialization.XmlElementAttribute(DataType="base64Binary")] System.Byte[] webId, string gamerTag, string teamName, System.UInt32 datasetId, System.UInt64 entityId, System.UInt32 action, QueryAttribute[] attributes)
		{
			Select(titleId,webId,gamerTag,teamName,datasetId,entityId,action,attributes);
		}

		public string WidgetGetXQSConfig(System.UInt32 titleId, [System.Xml.Serialization.XmlElementAttribute(DataType="base64Binary")] System.Byte[] webId, System.UInt64 haveVersion)
		{
			return GetXQSConfig(titleId,webId,haveVersion);
		}

		public System.UInt64 WidgetCompetitionCreate(System.UInt32 titleId, [System.Xml.Serialization.XmlElementAttribute(DataType="base64Binary")] System.Byte[] webId, string gamerTag, string teamName, System.UInt32 datasetId, QueryAttribute[] attributes)
		{
			return CompetitionCreate(titleId,webId,gamerTag,teamName,datasetId,attributes);
		}

		public System.UInt64 WidgetCompetitionCreateSingleElimination(
			System.UInt32 titleId,
			[System.Xml.Serialization.XmlElementAttribute(DataType="base64Binary")] System.Byte[] webId,
			string gamerTag,
			string teamName,
			System.UInt32 datasetId,
			System.UInt32 cPrivateSlots,
			System.UInt32 cPublicSlots,
			System.UInt32 cMinimumPlayers,
			System.DateTime dtRegistrationOpen,
			System.DateTime dtRegistrationClose,
			System.DateTime dtCompetitionStart,
			System.DateTime dtRoundOneStart,
			System.DateTime dtRoundOneEnd,
			System.UInt32 dwMatchReminderAdvanceMinutes,
			System.UInt32 UnitOrMask,
			System.UInt32 Interval,
			bool fTeamCompetition,
			System.UInt32 dwTeamSize,
			QueryAttribute[] additionalAttributes)
		{
			return CompetitionCreateSingleElimination(
				titleId, webId, gamerTag, teamName, datasetId, cPrivateSlots, cPublicSlots,
				cMinimumPlayers, dtRegistrationOpen, dtRegistrationClose, dtCompetitionStart,
				dtRoundOneStart, dtRoundOneEnd, dwMatchReminderAdvanceMinutes, UnitOrMask,
				Interval, fTeamCompetition, dwTeamSize, additionalAttributes);
		}

		public SearchResponse WidgetCompetitionSearch(System.UInt32 titleId, System.UInt32 datasetId, System.UInt32 queryId, System.UInt32 page, System.UInt32 resultsPerPage, QueryAttributeSpec[] specs, QueryAttribute[] attributes)
		{
			return CompetitionSearch(titleId,datasetId,queryId,page,resultsPerPage,specs,attributes);
		}

		public void WidgetCompetitionManageEntrant(System.UInt32 titleId, [System.Xml.Serialization.XmlElementAttribute(DataType="base64Binary")] System.Byte[] webId, string gamerTag, System.UInt32 action, string teamName, System.UInt32 datasetId, System.UInt64 competitionId, QueryAttribute[] attributes)
		{
			CompetitionManageEntrant(titleId,webId,gamerTag,action,teamName,datasetId,competitionId,attributes);
		}

		public void WidgetCompetitionCancel(System.UInt32 titleId, [System.Xml.Serialization.XmlElementAttribute(DataType="base64Binary")] System.Byte[] webId, string gamerTag, string teamName, System.UInt32 datasetId, System.UInt64 competitionId)
		{
			CompetitionCancel(titleId,webId,gamerTag,teamName,datasetId,competitionId);
		}

		public SearchResponse WidgetCompetitionTopology(System.UInt32 titleId, System.UInt32 datasetId, System.UInt64 competitionId, System.UInt32 page, System.UInt32 resultsPerPage, System.Int64 startingEventId, System.Int64 endingEventId, QueryAttributeSpec[] specs)
		{
			return CompetitionTopology(titleId,datasetId,competitionId,page,resultsPerPage,startingEventId,endingEventId,specs);
		}

		public SearchResponse WidgetCompetitionTopologySingleElimination(System.UInt32 titleId, System.UInt32 datasetId, System.UInt64 competitionId, System.UInt64 originEventId, System.UInt32 roundsForward, System.UInt32 roundsBackward, System.UInt32 topWidth, QueryAttributeSpec[] specs)
		{
			return CompetitionTopologySingleElimination(titleId,datasetId,competitionId,originEventId,roundsForward,roundsBackward,topWidth,specs);
		}

		override protected WebRequest GetWebRequest(Uri url)
		{
			WebRequest wr = base.GetWebRequest(new Uri(Url));

			if (requestInfo != null)
			{
				wr.Headers.Add("Subject-Name", requestInfo.SubjectName);
				wr.Headers.Add("Client-IP-Port", requestInfo.ClientIPPort);
				wr.Headers.Add("RequestId", requestInfo.RequestId);
			}

			return wr;
		}
	}
}

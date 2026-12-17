using System;
using System.Collections.Generic;
using UnityEngine;

namespace Canal420.Core.Campaign
{
    public static class CampaignSkuRules
    {
        public const int DemoMaxPlayableDay = 4;
        public const int FullCampaignMaxDay = 12;

        public static bool IsDemoSku
        {
            get
            {
#if CANAL420_DEMO
                return true;
#else
                return false;
#endif
            }
        }

        public static int ActiveMaxDay => IsDemoSku ? DemoMaxPlayableDay : FullCampaignMaxDay;

        public static int ClampDayForActiveSku(int dayIndex)
        {
            return Mathf.Clamp(dayIndex, 1, ActiveMaxDay);
        }

        public static bool IsDayPermittedInActiveSku(int dayIndex)
        {
            return dayIndex >= 1 && dayIndex <= ActiveMaxDay;
        }

        public static bool ShouldShowDemoEndScreenAfterDay(int dayIndex, int catalogDayCount = 4)
        {
            if (IsDemoSku)
                return dayIndex >= DemoMaxPlayableDay;

            int effectiveCap = Mathf.Clamp(catalogDayCount > 0 ? catalogDayCount : FullCampaignMaxDay, DemoMaxPlayableDay, FullCampaignMaxDay);
            return dayIndex >= effectiveCap;
        }
    }

    [CreateAssetMenu(fileName = "CampaignCatalog_Main", menuName = "Canal 420/Campaign/Campaign Catalog")]
    public sealed class CampaignCatalogSO : ScriptableObject
    {
        public string catalogId = "canal420_main";
        public List<DayDefinitionSO> days = new List<DayDefinitionSO>();
        public List<ItemDefinitionSO> itemCatalog = new List<ItemDefinitionSO>();
        public List<DocumentDefinitionSO> documentCatalog = new List<DocumentDefinitionSO>();

        public static CampaignCatalogSO LoadDefault()
        {
            return Resources.Load<CampaignCatalogSO>(Canal420AssetPaths.CampaignCatalogResourcePath);
        }

        public DayDefinitionSO GetDayDefinition(int dayNumber)
        {
            if (days == null)
                return null;

            for (int i = 0; i < days.Count; i++)
            {
                if (days[i] != null && days[i].dayNumber == dayNumber)
                    return days[i];
            }
            return null;
        }

        public ItemDefinitionSO GetItemDefinition(string itemId)
        {
            if (itemCatalog == null || string.IsNullOrWhiteSpace(itemId))
                return null;

            string norm = itemId.Trim().ToLowerInvariant();
            for (int i = 0; i < itemCatalog.Count; i++)
            {
                ItemDefinitionSO item = itemCatalog[i];
                if (item != null && string.Equals(item.itemId?.Trim(), norm, StringComparison.OrdinalIgnoreCase))
                    return item;
            }
            return null;
        }

        public DocumentDefinitionSO GetDocumentDefinition(string documentId)
        {
            if (documentCatalog == null || string.IsNullOrWhiteSpace(documentId))
                return null;

            string norm = documentId.Trim().ToLowerInvariant();
            for (int i = 0; i < documentCatalog.Count; i++)
            {
                DocumentDefinitionSO doc = documentCatalog[i];
                if (doc != null && string.Equals(doc.documentId?.Trim(), norm, StringComparison.OrdinalIgnoreCase))
                    return doc;
            }
            return null;
        }

        public int GetMaxAvailableDay(bool respectSku = true)
        {
            int definedMax = 0;
            if (days != null)
            {
                for (int i = 0; i < days.Count; i++)
                {
                    if (days[i] != null && days[i].dayNumber > definedMax)
                        definedMax = days[i].dayNumber;
                }
            }
            int skuCap = respectSku ? CampaignSkuRules.ActiveMaxDay : CampaignSkuRules.FullCampaignMaxDay;
            return definedMax > 0 ? Mathf.Min(definedMax, skuCap) : skuCap;
        }

        public bool CanContinueToDay(int dayNumber)
        {
            return CampaignSkuRules.IsDayPermittedInActiveSku(dayNumber);
        }
    }
}

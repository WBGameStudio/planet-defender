using System;
using System.Collections.Generic;
using UnityEngine;
#if (UNITY_ANDROID || UNITY_IOS)
using UnityEngine.Purchasing;
#endif

namespace PlanetDefender
{
    // In-app purchase (Unity IAP 5): a single non-consumable "remove ads". Removes forced (interstitial) ads only;
    // rewarded ads stay because the player chooses them. Restore is offered in Settings (App Store requirement).
    public static class StoreService
    {
        public static bool Ready { get; private set; }
        public static bool Busy { get; private set; }
        public static string Price { get; private set; } = "";
        public static event Action Changed;
        public static bool Supported => Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer;
        // Settings shows the purchase rows on phones, and in the editor while the App Review screenshot is rendered.
        public static bool ShowRows => Supported || PreviewRows;
#if UNITY_EDITOR
        public const string PreviewKey = "PD.Shots.StoreRows";
        static bool PreviewRows => UnityEditor.SessionState.GetBool(PreviewKey, false);
        public static void PreviewForShots(string price) { Ready = true; Busy = false; Price = price; Changed?.Invoke(); }
#else
        const bool PreviewRows = false;
#endif

#if (UNITY_ANDROID || UNITY_IOS)
        static StoreController store;
        static string productId;
        static MobileConfig startConfig;
        static bool connecting;

        public static async void Start(MobileConfig config)
        {
            if (store != null || connecting || !Supported) return;
            startConfig = config;
            productId = config.removeAdsProduct;
            connecting = true;
            try
            {
                store = UnityIAPServices.StoreController();
                store.OnProductsFetched += OnProducts;
                store.OnProductsFetchFailed += f => { Debug.LogWarning("IAP products: " + f.FailureReason); Changed?.Invoke(); };
                store.OnPurchasePending += OnPending;
                store.OnPurchaseFailed += f => { Busy = false; Debug.LogWarning("IAP purchase failed: " + f.FailureReason); Changed?.Invoke(); };
                store.OnPurchasesFetched += OnPurchases;
                store.OnCheckEntitlement += OnEntitlement;
                await store.Connect();
                FetchProducts();
            }
            catch (Exception e) { Debug.LogWarning("IAP start: " + e.Message); store = null; }
            finally { connecting = false; }
        }

        static void FetchProducts() =>
            store.FetchProducts(new List<ProductDefinition> { new ProductDefinition(productId, ProductType.NonConsumable) });

        // Settings calls this each time it opens: a store that failed to connect, or a product list that did not arrive
        // at launch (offline, App Store slow to answer), gets another try instead of leaving the purchase row disabled.
        public static void Retry()
        {
            if (!Supported || Ready || Busy || connecting) return;
            if (store == null) { if (startConfig != null) Start(startConfig); return; }
            try { FetchProducts(); } catch (Exception e) { Debug.LogWarning("IAP retry: " + e.Message); }
        }

        static void OnProducts(List<Product> products)
        {
            var p = store.GetProductById(productId);
            if (p != null)
            {
                Price = p.metadata?.localizedPriceString ?? "";
                Ready = true;
                store.CheckEntitlement(p);
            }
            store.FetchPurchases();
            Changed?.Invoke();
        }

        static void OnPurchases(Orders orders)
        {
            foreach (var order in orders.ConfirmedOrders) if (Contains(order.CartOrdered)) Grant();
            foreach (var order in orders.PendingOrders) if (Contains(order.CartOrdered)) { Grant(); store.ConfirmPurchase(order); }
        }

        static void OnEntitlement(Entitlement e)
        {
            if (e.Product?.definition.id == productId && (e.Status == EntitlementStatus.FullyEntitled || e.Status == EntitlementStatus.EntitledButNotFinished)) Grant();
        }

        static void OnPending(PendingOrder order)
        {
            if (Contains(order.CartOrdered))
            {
                Grant();
                PlaygamaBridgeAdapter.Analytics("iap_purchase", new Dictionary<string, object> { { "product", productId } });
            }
            store.ConfirmPurchase(order);
            Busy = false;
            Changed?.Invoke();
        }

        static bool Contains(ICart cart)
        {
            if (cart == null) return false;
            foreach (var item in cart.Items()) if (item.Product?.definition.id == productId) return true;
            return false;
        }

        static void Grant()
        {
            if (SaveService.Data.adsRemoved) return;
            SaveService.Data.adsRemoved = true;
            SaveService.Save();
            MobileAdsService.OnAdsRemoved();
            Changed?.Invoke();
        }

        public static void BuyRemoveAds()
        {
            if (!Ready || Busy || SaveService.Data.adsRemoved) return;
            Busy = true;
            Changed?.Invoke();
            store.PurchaseProduct(productId);
        }

        public static void Restore(Action<bool> done)
        {
            if (store == null) { done?.Invoke(false); return; }
            store.RestoreTransactions((ok, error) =>
            {
                if (!ok) Debug.LogWarning("IAP restore: " + error);
                store.FetchPurchases();
                done?.Invoke(ok);
            });
        }
#else
        public static void Start(MobileConfig config) { }
        public static void Retry() { }
        public static void BuyRemoveAds() { }
        public static void Restore(Action<bool> done) => done?.Invoke(false);
        static void Unused() { Changed?.Invoke(); Ready = false; Busy = false; Price = ""; }
#endif
    }
}

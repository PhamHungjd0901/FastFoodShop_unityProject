using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace FastFoodPrototype
{
    // Cửa hàng nhiều tab trên máy tính quán: Nguyên liệu (giỏ hàng xe tải có sẵn), Vật liệu xây, Thiết bị quán, Xe, Đồ nhân vật (+ nút Bảng giá món).
    // Bấm MUA là trừ tiền quán ngay; thiếu tiền thì nút bị khoá. Thiết bị giao ngay ra ô nhận hàng ở sân sau rồi giữ F để mang vào quán (GridPlacement);
    // xe đậu trước cửa quán (BicycleRide); vật liệu vào túi xây dựng (BuildSystem); đồ nhân vật có hiệu lực ngay. Tất cả lưu cùng SceneSave.
    public sealed class ComputerStore : MonoBehaviour
    {
        public enum Tab { Ingredients, Materials, Equipment, Vehicles, Character }
        sealed class Entry { public string name, note; public int price; public System.Func<string> blocked, buy; }
        public PurchasingComputer computer;
        public Tab tab;
        public static readonly HashSet<string> Owned = new HashSet<string>(); // đồ nhân vật đã mua
        const string BikePrefix = "store-bike/", DecorPrefix = "store/";
        const int Rows = 9;
        static readonly Vector3 Parking = new Vector3(.5f, .08f, -2f); // chỗ đậu xe đạp có sẵn trước cửa quán
        static readonly string[] tabNames = { "NGUYÊN LIỆU", "VẬT LIỆU XÂY", "THIẾT BỊ QUÁN", "XE", "ĐỒ NHÂN VẬT" };
        static StoreCatalog cached; static int baseBag; static float baseWalk, baseRun, baseMove;
        public static StoreCatalog Catalog { get { if (!cached) cached = Resources.Load<StoreCatalog>("StoreCatalog"); return cached; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetSession() { Owned.Clear(); baseBag = 0; }

        GameObject page; TMP_Text title, info, message, pageText; Button prev, next; MenuPriceUI prices; GameObject[] cartOnly;
        readonly Button[] tabs = new Button[5]; readonly TMP_Text[] names = new TMP_Text[Rows], notes = new TMP_Text[Rows], priceTexts = new TMP_Text[Rows]; readonly Button[] buys = new Button[Rows];
        readonly List<Entry> entries = new List<Entry>(); int pageIndex; float nextRefresh;
        public bool IsOpen => page && page.activeSelf;
        public static ComputerStore Ensure(PurchasingComputer pc)
        { var s = pc.GetComponent<ComputerStore>(); if (!s) { s = pc.gameObject.AddComponent<ComputerStore>(); s.computer = pc; s.Build(); } return s; }

        // ---------- Mở tab, mua hàng ----------
        public void Show(Tab value)
        {
            tab = value; pageIndex = 0; message.text = ""; if (prices) prices.Close();
            entries.Clear(); var products = computer.catalogue.products;
            if (tab == Tab.Materials && BuildSystem.Current)
                foreach (var m in BuildSystem.Current.catalog.materials) { var mat = m; Add($"{m.title} · {m.packUnits} {m.unit}", null, m.packPrice, null, () => { BuildSystem.Current.BuyMaterial(mat, out var r); return r; }); }
            if (tab == Tab.Equipment)
            {
                for (int i = 0; i < products.Length; i++) if (products[i].IsEquipment) { int n = i; Add(products[i].title, "Thiết bị bếp dùng được ngay · giao ra sân sau", products[i].price, NoBay, () => BuyProduct(n)); }
                foreach (var it in Items(StoreCatalog.Kind.Decor))
                {
                    if (IsBoxedDecor(it) && CargoDelivery.Current)
                        Add(it.title, "Giao trong thùng · mở khi đặt vào bếp hoặc kho", it.price, NoReceivingSlot, () => BuyBoxedDecor(it));
                    else Add(it.title, it.note, it.price, NoBay, () => BuyDecor(it));
                }
            }
            if (tab == Tab.Vehicles) foreach (var it in Items(StoreCatalog.Kind.Vehicle)) Add(it.title, it.note, it.price, () => FreeParking() == null ? "Trước quán hết chỗ đậu xe." : null, () => BuyBike(it));
            if (tab == Tab.Character) foreach (var it in Items(StoreCatalog.Kind.Character)) Add(it.title, it.note, it.price, () => Owned.Contains(it.id) ? "Đã có" : null, () => BuyCharacter(it));
            entries.Sort((a, b) => a.price.CompareTo(b.price)); Refresh();
        }
        void Add(string name, string note, int price, System.Func<string> blocked, System.Func<string> buy) => entries.Add(new Entry { name = name, note = note, price = price, blocked = blocked, buy = buy });
        static IEnumerable<StoreCatalog.Item> Items(StoreCatalog.Kind kind) => Catalog ? Catalog.items.Where(i => i.kind == kind) : Enumerable.Empty<StoreCatalog.Item>();
        string Blocked(Entry e) { var why = e.blocked != null ? e.blocked() : null; return why ?? (e.price > computer.shop.Money ? $"Không đủ tiền: cần ${e.price:N0}." : null); }
        public void Buy(int row)
        {
            int at = pageIndex * Rows + row; if (at < 0 || at >= entries.Count) return; var e = entries[at];
            var why = Blocked(e); message.text = why ?? e.buy(); if (why == null) computer.shop.hud.Notify(message.text);
            Physics.SyncTransforms(); Refresh(); // cập nhật va chạm của món vừa giao, để lần mua kế tiếp thấy ô sân sau / chỗ đậu đã có đồ
        }
        bool Pay(int price) { if (!computer.shop.Spend(price)) return false; if (ShopDay.Current) ShopDay.Current.RecordPurchase(0, price); return true; }
        string NoBay() => FreeBay() ? null : "Sân sau hết chỗ: giữ F mang thiết bị trước vào quán.";
        Transform FreeBay() => computer.delivery.equipmentBays.FirstOrDefault(b => !Physics.OverlapBox(b.position + Vector3.up, new Vector3(.85f, 1, .65f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(c => c.GetComponentInParent<MovableEquipment>()));
        static string Delivered(string name, int price) => $"Đã mua {name} · -${price:N0}. Hàng ở sân sau: giữ F để mang vào quán (khi quán đóng).";
        string BuyProduct(int index)
        {
            var bay = FreeBay(); var p = computer.catalogue.products[index]; if (!bay || !Pay(p.price)) return "Chưa mua được.";
            var item = Instantiate(p.equipment, bay.position, Quaternion.identity); item.name = p.title; if (ShopDay.Current) ShopDay.Current.saves.Register(item.gameObject, index);
            return Delivered(p.title, p.price);
        }
        string BuyDecor(StoreCatalog.Item it)
        { var bay = FreeBay(); if (!bay || !Pay(it.price)) return "Chưa mua được."; BuildDecor(it).transform.position = bay.position; return Delivered(it.title, it.price); }
        static bool IsBoxedDecor(StoreCatalog.Item it) => it != null && (it.id == "plates" || it.id == "trays");
        StockSlot FreeReceivingSlot() => computer.delivery.receivingSlots.FirstOrDefault(s => s && !s.item && !s.reserved);
        string NoReceivingSlot() => FreeReceivingSlot() ? null : "Hết ô nhận thùng ở sân sau.";
        string BuyBoxedDecor(StoreCatalog.Item it)
        {
            var slot = FreeReceivingSlot();
            if (!slot || !Pay(it.price)) return "Chưa mua được.";
            slot.Put(CargoDelivery.Current.CreateStorePackage(it, true).stock, false);
            return $"Đã mua {it.title} · -${it.price:N0}. Lấy thùng ở sân sau rồi đặt vào bếp hoặc kho.";
        }
        internal static StoreCatalog.Item FindBoxedDecor(string productId)
        {
            if (string.IsNullOrEmpty(productId) || !productId.StartsWith(DecorPrefix) || !Catalog) return null;
            var item = Catalog.Find(productId.Substring(DecorPrefix.Length));
            return IsBoxedDecor(item) && item.prefab ? item : null;
        }
        string BuyBike(StoreCatalog.Item it)
        {
            var at = FreeParking(); if (at == null || !Pay(it.price)) return "Chưa mua được.";
            CreateBike(it, BikePrefix + it.id + "/" + System.Guid.NewGuid().ToString("N").Substring(0, 8)).RestoreParkedPose(at.Value, Quaternion.Euler(0, 90, 0));
            return $"Đã mua {it.title} · -${it.price:N0}. Xe đậu trước cửa quán: lại gần bấm E để lên xe.";
        }
        string BuyCharacter(StoreCatalog.Item it) { if (!Pay(it.price)) return "Chưa mua được."; Owned.Add(it.id); ApplyOwned(); return $"Đã mua {it.title} · -${it.price:N0}. {it.note}."; }

        // ---------- Đồ trang bị quán: dựng từ mô hình có sẵn, thành MovableEquipment để dời bằng GridPlacement ----------
        static Bounds BoundsOf(GameObject go)
        { var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * .3f); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
        // Mô hình mua ngoài dùng shader Standard (pipeline cũ) nên bị hồng trong URP: đổi sang URP Lit, giữ texture / màu / normal map
        static readonly Dictionary<Material, Material> urp = new Dictionary<Material, Material>();
        static Material Urp(Material source)
        {
            if (source && source.shader && source.shader.isSupported &&
                !source.shader.name.StartsWith("Standard") && !source.shader.name.StartsWith("Legacy Shaders/") &&
                source.shader.name != "Hidden/InternalErrorShader") return source;
            if (source && urp.TryGetValue(source, out var done) && done) return done;
            var lit = Shader.Find("Universal Render Pipeline/Lit"); if (!lit) return source;
            if (!source) return fallbackMaterial ? fallbackMaterial : fallbackMaterial = new Material(lit);
            var m = new Material(lit) { name = source.name + " (URP)" };
            if (source.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
            else if (source.HasProperty("_MainTex")) m.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
            if (source.HasProperty("_BaseColor")) m.SetColor("_BaseColor", source.GetColor("_BaseColor"));
            else if (source.HasProperty("_Color")) m.SetColor("_BaseColor", source.GetColor("_Color"));
            if (source.HasProperty("_BumpMap") && source.GetTexture("_BumpMap")) { m.SetTexture("_BumpMap", source.GetTexture("_BumpMap")); m.EnableKeyword("_NORMALMAP"); }
            if (source.HasProperty("_Metallic")) m.SetFloat("_Metallic", source.GetFloat("_Metallic")); if (source.HasProperty("_Glossiness")) m.SetFloat("_Smoothness", source.GetFloat("_Glossiness"));
            return urp[source] = m;
        }
        static Material fallbackMaterial;
        internal static void RepairMaterials(GameObject root)
        {
            if (!root || !UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline) return;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    var repaired = Urp(materials[i]);
                    if (repaired == materials[i]) continue;
                    materials[i] = repaired;
                    changed = true;
                }
                if (changed) renderer.sharedMaterials = materials;
            }
        }
        internal static GameObject BuildUtensilStack(StoreCatalog.Item item)
        {
            var root = new GameObject(item.title);
            float y = 0;
            for (int i = 0; i < Mathf.Max(1, item.count); i++)
            {
                var model = Instantiate(item.prefab, root.transform, false);
                model.transform.localScale *= item.scale;
                var bounds = BoundsOf(model);
                model.transform.position += new Vector3(-bounds.center.x, y - bounds.min.y, -bounds.center.z);
                y += bounds.size.y;
            }
            return root;
        }
        public static GameObject BuildDecor(StoreCatalog.Item it)
        {
            var root = new GameObject(it.title); float y = 0;
            if (it.stand) { var s = GameObject.CreatePrimitive(PrimitiveType.Cube); s.name = "Kệ để"; s.transform.SetParent(root.transform, false); s.transform.localScale = new Vector3(.5f, .7f, .5f); s.transform.localPosition = new Vector3(0, .35f, 0); s.GetComponent<Renderer>().material.color = new Color(.45f, .3f, .18f); y = .7f; }
            for (int n = 0; n < Mathf.Max(1, it.count); n++) // xếp chồng: dĩa, khay
            {
                var m = Instantiate(it.prefab, root.transform, false); m.transform.localScale *= it.scale; foreach (var rb in m.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true;
                RepairMaterials(m);
                var b = BoundsOf(m); m.transform.position += new Vector3(-b.center.x, y - b.min.y, -b.center.z); y += b.size.y;
            }
            var all = BoundsOf(root); var equipment = root.AddComponent<MovableEquipment>(); equipment.displayName = it.title; equipment.localCenter = all.center; equipment.size = all.size;
            if (!root.GetComponentsInChildren<Collider>().Any(c => !c.isTrigger)) { var box = root.AddComponent<BoxCollider>(); box.center = all.center; box.size = all.size; }
            PersistIdentity.Ensure(root); var identity = root.GetComponent<PersistIdentity>(); identity.spawned = true; identity.productId = DecorPrefix + it.id;
            root.AddComponent<DemolitionPart>().title = it.title; PunkDamage.Purchased(root,it.id);return root;
        }
        // SceneSave gọi khi tải: dựng lại đồ trang bị đã mua theo mã "store/<id>"
        public static GameObject Rebuild(string productId)
        {
            if (string.IsNullOrEmpty(productId) || !productId.StartsWith(DecorPrefix) || !Catalog) return null;
            var it = Catalog.Find(productId.Substring(DecorPrefix.Length)); return it != null && it.prefab ? BuildDecor(it) : null;
        }

        // ---------- Xe: bản sao xe đạp của quán, đậu cạnh chỗ đậu có sẵn trước cửa ----------
        static Vector3? FreeParking()
        {
            for (int k = 1; k <= 8; k++)
            {
                var at = Parking + Vector3.right * ((k % 2 == 1 ? 1 : -1) * 2.2f * ((k + 1) / 2));
                if (!Physics.OverlapBox(at + Vector3.up * .75f, new Vector3(1, .5f, .45f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(c => !c.GetComponentInParent<FPSController>())) return at;
            }
            return null;
        }
        static BicycleRide CreateBike(StoreCatalog.Item it, string id)
        {
            var go = Instantiate(it.prefab); go.name = it.title; var bike = go.GetComponent<BicycleRide>(); bike.saveId = id;
            if (it.speed > 0) bike.speed = it.speed; if (it.fastSpeed > 0) bike.fastSpeed = it.fastSpeed; return bike;
        }
        public static int BikeCount(string itemId) => FindObjectsByType<BicycleRide>(FindObjectsSortMode.None).Count(b => b.saveId.StartsWith(BikePrefix + itemId + "/"));
        // SceneSave gọi trước khi đặt lại vị trí xe: bỏ xe mua không có trong bản lưu, tạo lại xe mua có trong bản lưu
        public static void RestoreBikes(BicycleSaveData[] saved)
        {
            var ids = new HashSet<string>((saved ?? new BicycleSaveData[0]).Select(b => b.id).Where(id => id != null && id.StartsWith(BikePrefix)));
            foreach (var bike in FindObjectsByType<BicycleRide>(FindObjectsSortMode.None))
                if (bike.saveId.StartsWith(BikePrefix) && !ids.Contains(bike.saveId) && !bike.IsRiding) { bike.gameObject.SetActive(false); Destroy(bike.gameObject); }
            var have = new HashSet<string>(FindObjectsByType<BicycleRide>(FindObjectsSortMode.None).Select(b => b.saveId));
            foreach (var id in ids) if (!have.Contains(id) && Catalog) { var it = Catalog.Find(id.Split('/')[1]); if (it != null && it.prefab) CreateBike(it, id); }
        }

        // ---------- Đồ nhân vật: cộng ô túi đồ, tốc độ di chuyển ----------
        public static void ApplyOwned()
        {
            var inventory = PlayerInventory.Current; if (!inventory) return;
            var third = inventory.GetComponent<IUHThirdPerson>(); var fps = inventory.GetComponent<FPSController>();
            if (baseBag == 0) { baseBag = inventory.capacity; if (third) { baseWalk = third.walkSpeed; baseRun = third.runSpeed; } if (fps) baseMove = fps.moveSpeed; }
            var items = Owned.Select(id => Catalog ? Catalog.Find(id) : null).Where(i => i != null).ToArray(); float k = 1 + items.Sum(i => i.moveBonus);
            inventory.capacity = baseBag + items.Sum(i => i.bagSlots); if (third) { third.walkSpeed = baseWalk * k; third.runSpeed = baseRun * k; } if (fps) fps.moveSpeed = baseMove * k;
        }
        public static void RestoreOwned(string[] ids) { Owned.Clear(); if (ids != null) foreach (var id in ids) Owned.Add(id); ApplyOwned(); }

        // ---------- Giao diện ----------
        void Update()
        {
            if (!computer.IsVisible) return; bool pricePage = prices && prices.IsOpen;
            page.SetActive(tab != Tab.Ingredients && !pricePage); foreach (var g in cartOnly) g.SetActive(tab == Tab.Ingredients);
            for (int i = 0; i < tabs.Length; i++) tabs[i].targetGraphic.color = i == (int)tab && !pricePage ? new Color(.2f, .58f, .64f) : new Color(.13f, .3f, .34f);
            if (IsOpen && Time.unscaledTime >= nextRefresh) Refresh();
        }
        void Refresh()
        {
            nextRefresh = Time.unscaledTime + .25f; if (!page) return;
            int pages = Mathf.Max(1, (entries.Count + Rows - 1) / Rows); pageIndex = Mathf.Clamp(pageIndex, 0, pages - 1);
            title.text = tabNames[(int)tab] + $"   <size=70%>Quỹ quán ${computer.shop.Money:N0}</size>";
            info.text = tab == Tab.Materials ? "Vật liệu vào túi xây dựng, dùng khi xây nhà / mở rộng quán." : tab == Tab.Equipment ? "Khay và dĩa giao theo thùng. Với thiết bị khác, đóng quán rồi giữ F để dời."
                : tab == Tab.Vehicles ? "Xe đậu ngay trước cửa quán. Lại gần bấm E để lên xe, dùng đi giao hàng tận nơi." : "Đồ dùng cho nhân vật, có tác dụng ngay và giữ nguyên khi tải lại.";
            for (int i = 0; i < Rows; i++)
            {
                int at = pageIndex * Rows + i; bool show = at < entries.Count; names[i].transform.parent.gameObject.SetActive(show); if (!show) continue;
                var e = entries[at]; var why = Blocked(e); string note = e.note;
                if (tab == Tab.Materials && BuildSystem.Current) { var m = BuildSystem.Current.catalog.materials.FirstOrDefault(x => e.name.StartsWith(x.title)); if (m != null) note = $"Đang có {BuildSystem.Current.Units(m.id)} {m.unit}"; }
                if (tab == Tab.Vehicles) { var it = Catalog.items.FirstOrDefault(x => x.title == e.name); if (it != null) note += $" · đang có {BikeCount(it.id)} chiếc"; }
                names[i].text = e.name; priceTexts[i].text = $"${e.price:N0}"; notes[i].text = why != null ? $"<color=#ffb04d>{why}</color>" : note;
                buys[i].interactable = why == null; buys[i].GetComponentInChildren<TMP_Text>().text = why == "Đã có" ? "ĐÃ CÓ" : "MUA";
            }
            pageText.text = $"Trang {pageIndex + 1}/{pages}"; prev.gameObject.SetActive(pages > 1); next.gameObject.SetActive(pages > 1); pageText.gameObject.SetActive(pages > 1);
        }
        RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        { var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        TMP_Text Text(string name, Transform parent, Vector2 pos, Vector2 size, string value, float fontSize = 19)
        { var t = Rect(name, parent, pos, size).gameObject.AddComponent<TextMeshProUGUI>(); t.font = computer.walletText.font; t.fontSize = fontSize; t.color = Color.white; t.text = value; t.raycastTarget = false; return t; }
        Button MakeButton(string name, Transform parent, Vector2 pos, Vector2 size, string label, UnityEngine.Events.UnityAction action, float fontSize = 19)
        {
            var r = Rect(name, parent, pos, size); var image = r.gameObject.AddComponent<Image>(); image.color = new Color(.13f, .3f, .34f);
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = image; b.onClick.AddListener(action);
            var t = Text("Label", r, Vector2.zero, size, label, fontSize); t.alignment = TextAlignmentOptions.Center; return b;
        }
        void Build()
        {
            var screen = computer.panel.transform; prices = GetComponent<MenuPriceUI>();
            cartOnly = new[] { "Clear cart", "Previous catalogue page", "Next catalogue page", "Catalogue page" }.Select(n => screen.Find(n)).Where(t => t).Select(t => t.gameObject).ToArray();
            // Nút mở/đóng quán thu hẹp lại để chừa chỗ cho hàng tab
            var toggle = screen.Find("Toggle shop") as RectTransform;
            if (toggle)
            {
                toggle.sizeDelta = new Vector2(240, 42); var label = computer.stateText.rectTransform;
                if (label.parent == toggle) { label.anchorMin = Vector2.zero; label.anchorMax = Vector2.one; label.offsetMin = new Vector2(6, 0); label.offsetMax = new Vector2(-6, 0); }
                computer.stateText.enableAutoSizing = true; computer.stateText.fontSizeMax = computer.stateText.fontSize; computer.stateText.fontSizeMin = 11;
            }
            for (int i = 0; i < tabs.Length; i++) { var t = (Tab)i; tabs[i] = MakeButton("Store tab " + t, screen, new Vector2(276 + i * 138, -78), new Vector2(132, 42), tabNames[i], () => Show(t), 15); }
            var p = Rect("Store page", screen, new Vector2(28, -128), new Vector2(1074, 595)); page = p.gameObject;
            p.gameObject.AddComponent<Image>().color = new Color(.06f, .09f, .11f, 1); // nền đặc: che giỏ nguyên liệu phía dưới
            title = Text("Title", p, new Vector2(20, -10), new Vector2(1030, 38), "", 26);
            info = Text("Info", p, new Vector2(20, -48), new Vector2(1030, 30), "", 16);
            Text("Column name", p, new Vector2(20, -82), new Vector2(330, 26), "<color=#9fb8c0>MÓN HÀNG</color>", 15);
            Text("Column note", p, new Vector2(360, -82), new Vector2(420, 26), "<color=#9fb8c0>GHI CHÚ</color>", 15);
            Text("Column price", p, new Vector2(790, -82), new Vector2(110, 26), "<color=#9fb8c0>GIÁ</color>", 15);
            for (int i = 0; i < Rows; i++)
            {
                int row = i; var r = Rect("Store row " + i, p, new Vector2(0, -110 - i * 46), new Vector2(1074, 42));
                names[i] = Text("Name", r, new Vector2(20, -4), new Vector2(330, 36), "", 19);
                notes[i] = Text("Note", r, new Vector2(360, -1), new Vector2(420, 42), "", 15); notes[i].alignment = TextAlignmentOptions.MidlineLeft;
                priceTexts[i] = Text("Price", r, new Vector2(790, -4), new Vector2(110, 36), "", 20);
                buys[i] = MakeButton("Buy", r, new Vector2(910, -1), new Vector2(140, 40), "MUA", () => Buy(row));
            }
            message = Text("Message", p, new Vector2(20, -522), new Vector2(720, 66), "", 16);
            prev = MakeButton("Previous store page", p, new Vector2(760, -530), new Vector2(60, 36), "<", () => { pageIndex--; Refresh(); });
            next = MakeButton("Next store page", p, new Vector2(830, -530), new Vector2(60, 36), ">", () => { pageIndex++; Refresh(); });
            pageText = Text("Store page number", p, new Vector2(900, -534), new Vector2(160, 30), "", 16);
            page.SetActive(false);
        }
    }
}

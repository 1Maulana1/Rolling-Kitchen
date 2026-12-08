using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>Satu baris bahan di layar Pasar: nama (+ jumlah dimiliki), harga + tren, sisa stok pedagang, tombol beli.</summary>
    public class MarketRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private TMP_Text stockText;
        [SerializeField] private Button buyButton;

        [Header("Teks")]
        [Tooltip("{0} = harga.")]
        [SerializeField] private string teksHarga = "Rp {0:N0}";
        [Tooltip("Harga lama dicoret saat diskon, di depan harga. {0} = harga lama.")]
        [SerializeField] private string teksHargaLama = "<size=75%><color=#999999><s>{0:N0}</s></color></size> ";
        [SerializeField] private string teksNaik = " <color=#E64D4D>▲</color>";
        [SerializeField] private string teksTurun = " <color=#4DCC66>▼</color>";
        [Tooltip("{0} = nama bahan, {1} = jumlah yang dimiliki.")]
        [SerializeField] private string teksPunya = "{0} <size=70%><color=#AAAAAA>punya {1}</color></size>";
        [SerializeField] private string teksHabis = "<color=#E64D4D>Habis</color>";
        [Tooltip("Sisa 3 atau kurang. {0} = sisa.")]
        [SerializeField] private string teksSisaSedikit = "<color=#FFB040>Sisa {0}</color>";
        [Tooltip("{0} = sisa.")]
        [SerializeField] private string teksSisa = "Sisa {0}";

        public IngredientData Ingredient { get; private set; }

        public void Bind(IngredientData item, Action<IngredientData> onBuy)
        {
            Ingredient = item;
            if (nameText) nameText.text = item.displayName;
            buyButton.onClick.RemoveAllListeners();
            buyButton.onClick.AddListener(() => onBuy(item));
        }

        /// <summary>Perbarui angka. Baris meredup bila stok pedagang habis.</summary>
        public void Refresh(int price, int basePrice, int trend, int vendorStock, int owned, bool canBuy)
        {
            string arrow = trend > 0 ? teksNaik : trend < 0 ? teksTurun : "";
            string old = basePrice > price ? Teks.F(teksHargaLama, basePrice) : "";
            if (priceText) priceText.text = old + Teks.F(teksHarga, price) + arrow;

            if (nameText)
                nameText.text = owned > 0
                    ? Teks.F(teksPunya, Ingredient.displayName, owned)
                    : Ingredient.displayName;

            // Sisa sedikit = harga mahal, jadi diberi warna peringatan.
            if (stockText)
                stockText.text = vendorStock <= 0 ? teksHabis
                               : vendorStock <= 3 ? Teks.F(teksSisaSedikit, vendorStock)
                               : Teks.F(teksSisa, vendorStock);
            if (buyButton) buyButton.interactable = canBuy;

            var c = vendorStock > 0 ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            if (nameText) nameText.color = c;
            if (priceText) priceText.color = c;
        }
    }
}

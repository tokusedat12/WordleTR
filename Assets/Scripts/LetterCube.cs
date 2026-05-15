using UnityEngine; 
using TMPro; // TextMeshPro kütüphanesi.
using System.Collections; // Coroutine (zamanlanmýþ/kare kare iþleyen animasyon)

public class LetterCube : MonoBehaviour 
{
    // [Header] etiketi, Unity Inspector panelinde deðiþkenleri kategorize edip düzenli görünmesini saðlar.
    [Header("Bileþenler")]

    // Küpün içindeki yazýyý kontrol edeceðimiz metin bileþeni.
    public TextMeshPro textComponent;

    // Küpün rengini ve dýþ görünüþünü deðiþtirme.
    public MeshRenderer cubeRenderer;

    [Header("Animasyon Ayarlarý")]
    // Küpün dönmesi 0.4 saniye
    public float flipDuration = 0.4f;

  
    private MaterialPropertyBlock propBlock;

    //ilk an çalýþan fonksiyon.
    void Awake()
    {
        // Kod her çalýþtýðýnda gereksiz bellek tüketimi yapmamak için hafýzada PropertyBlock objesini bir kez oluþturuyoruz.
        propBlock = new MaterialPropertyBlock();
    }

    // --- HARF KONTROL FONKSÝYONLARI ---

    // Dýþarýdan (GameManager'dan) gelen harfi alýp küpün metnine (text) yazar.
    public void SetLetter(string letter) { textComponent.text = letter; }

    // Silme (Backspace) tuþuna basýldýðýnda küpün içindeki yazýyý anýnda temizler.
    public void ClearLetter() { textComponent.text = ""; }

    // Kelime kontrolü yapýlýrken GameManager'ýn "Bu küpün içinde hangi harf var?" sorusuna cevap verir.
    public string GetLetter() { return textComponent.text; }

    // --- RENK KONTROL FONKSÝYONU ---

    // Küpün rengini (Yeþil, Sarý veya Gri) deðiþtiren profesyonel ve evrensel fonksiyon.
    public void SetColor(Color newColor)
    {
        
        if (cubeRenderer != null)
        {
           
            cubeRenderer.GetPropertyBlock(propBlock);

            // Yeni rengi atýyoruz. Oyunun tüm Unity versiyonlarýnda hatasýz çalýþmasý için iki ihtimali de yazýyoruz:
            propBlock.SetColor("_Color", newColor);      
            propBlock.SetColor("_BaseColor", newColor);  

            
            cubeRenderer.SetPropertyBlock(propBlock);
        }
    }

    // --- ANÝMASYON FONKSÝYONLARI ---


    public void AnimateFlip(Color targetColor)
    {
        
        StartCoroutine(FlipCoroutine(targetColor));
    }

    
    private IEnumerator FlipCoroutine(Color targetColor)
    {
        float elapsedTime = 0f; 
        float halfDuration = flipDuration / 2f; // Animasyonun yarýsý (Küpün tamamen ezilme süresi).
        Vector3 originalScale = transform.localScale; // Küpün orijinal boyutunu (x:1, y:1, z:1) hafýzaya alýyoruz.

       
        while (elapsedTime < halfDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / halfDuration; // 0 ile 1 arasýnda animasyonun ne kadarýnýn bittiðini hesapla (Yüzde).

            // Vector3.Lerp komutu: Baþlangýç boyutu ile bitiþ boyutu (Y'nin sýfýr olmasý) arasýnda yumuþak geçiþ yapar.
            transform.localScale = Vector3.Lerp(originalScale, new Vector3(originalScale.x, 0f, originalScale.z), t);

            
            yield return null;
        }

        
        SetColor(targetColor);

        // 2. AÞAMA: Rengi deðiþen küpü tekrar orijinal boyutuna geri büyüt.
        elapsedTime = 0f; // Kronometreyi ikinci aþama için sýfýrla.
        while (elapsedTime < halfDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / halfDuration;

            transform.localScale = Vector3.Lerp(new Vector3(originalScale.x, 0f, originalScale.z), originalScale, t);

            yield return null;
        }

        // Animasyon bitiminde ondalýk matematiksel hatalar kalmasýn diye boyutu kesin olarak orijinal haline mühürlüyoruz.
        transform.localScale = originalScale;
    }
}
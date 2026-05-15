using UnityEngine; 

public class GridManager : MonoBehaviour 
{
    
    [Header("Grid Ayarlarý")]

    // Sahnede çoðaltýlacak olan o tek, kusursuz küp þablonumuz (Prefab).
    // Oyunu tasarlarken 30 küpü elle koymak yerine, bu þablonu koda verip "Bundan üret" diyoruz.
    public GameObject letterCubePrefab;

    
    public int rows = 6;
    public int columns = 5;

    // Küplerin birbirine yapýþmamasý, aralarýnda boþluk kalmasý için mesafe çarpaný.
    public float spacing = 1.2f;

    
    private LetterCube[,] gridArray;

    
    void Start()
    {
        CreateGrid();
    }

    // Sahneye küpleri dizen asýl motor fonksiyonumuz.
    void CreateGrid()
    {
        // Hafýzada sütun ve satýr sayýsý kadar (5x6 = 30) boþluk açýyoruz.
        gridArray = new LetterCube[columns, rows];

       
        // Bu formül sayesinde sütun ve satýr sayýsý ne olursa olsun, oyun tahtasý her zaman ekranýn TAM ORTASINA hizalanýr.
        float startX = -(columns * spacing) / 2f + (spacing / 2f);
        float startY = (rows * spacing) / 2f - (spacing / 2f);

        
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                // Mevcut X ve Y döngü deðerine göre o anki küpün sahnede nerede duracaðýný hesaplýyoruz.
                Vector3 position = new Vector3(startX + (x * spacing), startY - (y * spacing), 0);

               
                GameObject newCube = Instantiate(letterCubePrefab, position, Quaternion.identity);

                // Hiyerarþi düzeni: Sahnede 30 tane küp ortalýkta daðýnýk durmasýn diye, hepsini GridManager objesinin içine (altýna) topluyoruz.
                newCube.transform.parent = this.transform;

                // Küplere kodlama/hata ayýklama anýnda kolay bulmak için "Cube_0_0", "Cube_4_5" gibi koordinat isimleri veriyoruz.
                newCube.name = $"Cube_{x}_{y}";

                
                gridArray[x, y] = newCube.GetComponent<LetterCube>();
            }
        }
    }

 
    public LetterCube GetCube(int x, int y)
    {
        return gridArray[x, y]; 
    }
}
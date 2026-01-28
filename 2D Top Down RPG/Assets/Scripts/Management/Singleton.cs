using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Bu script diðer script'ler tarafýndan miras alýnacak (Inheritance)
public class Singleton<T> : MonoBehaviour where T : Singleton<T>
{
    private static T instance;
    public static T Instance { get { return instance; } }

    protected virtual void Awake()
    {
        // Eðer zaten bir instance varsa ve bu "ben" deðilsem, yok et
        if (instance != null && this.gameObject != null)
        {
            Destroy(this.gameObject);
        }
        else
        {
            // Ben ilk ve tekim, kendimi ata
            instance = (T)this;
        }

        // Parent objem yoksa, sahne geçiþinde yok etme
        if (!gameObject.transform.parent)
        {
            DontDestroyOnLoad(gameObject);
        }
    }
}
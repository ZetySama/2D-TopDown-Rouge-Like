using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Singleton<SceneManagement>'tan miras alýyor -> Kalýcý Obje
public class SceneManagement : Singleton<SceneManagement>
{
    // Hangi kapýdan geçildiðini tutan deðiþken
    public string SceneTransitionName { get; private set; }

    // Bu fonksiyonu AreaExit (Çýkýþ Kapýsý) çaðýracak
    public void SetTransitionName(string sceneTransitionName)
    {
        this.SceneTransitionName = sceneTransitionName;
    }
}
using System.Collections;
using UnityEngine;

public class SoundTestDirector : MonoBehaviour
{
    [SerializeField] SoundData musicData;
    private SoundHandler test;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StartCoroutine(TestGiver());        
    }

    void TestOne() // testing SoundManager.Instance.PlaySound()
    {
        test = SoundManager.Instance.PlaySound(musicData, new Vector3(0,0,0)); // random clip
        //SoundManager.Instance.PlaySound(musicData, 2); // index in range.

        // Things that causes errors.
        SoundManager.Instance.PlaySound(musicData, 99); // index out of range error.

    }
    void TestTwo()
    {
        test = SoundManager.Instance.PlaySound(musicData,20f);
        SoundManager.Instance.PlaySound(musicData);
    }

    private IEnumerator TestGiver()
    {
        for (int i = 0; i < 1; i++)
        {
            TestTwo();
            yield return new WaitForSeconds(Random.Range(5, 6));
            SoundManager.Instance.PauseSound(test);
            yield return new WaitForSeconds(Random.Range(7, 8));
            SoundManager.Instance.ResumeSound(test);
            yield return new WaitForSeconds(Random.Range(7, 8));
            SoundManager.Instance.StopSound(test, 6f);
        }
    }
}

using System.Collections;
using UnityEngine;

public class BusStopVisual : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform shelter;
    public Transform[] passengers;

    [Header("Спрайты людей (каждому достанется случайный)")]
    public Sprite[] passengerSprites;

    [Header("Настройки")]
    public float shelterOffsetX = 3f;
    public float walkSpeed = 2.5f;

    public int WaitingCount { get; private set; }

    void Awake()
    {
        float side = transform.position.x < 0f ? -1f : 1f;

        if (shelter != null)
        {
            Vector3 lp = shelter.localPosition;
            lp.x = side * Mathf.Abs(shelterOffsetX);
            shelter.localPosition = lp;

            var sr = shelter.GetComponent<SpriteRenderer>();
            if (sr != null) sr.flipX = side < 0f;
        }

        WaitingCount = Random.Range(0, passengers.Length + 1);
        for (int i = 0; i < passengers.Length; i++)
        {
            if (passengers[i] == null) continue;
            passengers[i].gameObject.SetActive(i < WaitingCount);

            if (passengerSprites != null && passengerSprites.Length > 0)
            {
                var psr = passengers[i].GetComponent<SpriteRenderer>();
                if (psr != null)
                    psr.sprite = passengerSprites[Random.Range(0, passengerSprites.Length)];
            }

            Vector3 lp = passengers[i].localPosition;
            lp.x = side * (Mathf.Abs(shelterOffsetX) - 0.3f - 0.35f * i);
            passengers[i].localPosition = lp;
        }
    }

    public void PlayBoarding(Vector3 busPosition)
    {
        for (int i = 0; i < WaitingCount && i < passengers.Length; i++)
        {
            if (passengers[i] != null)
                StartCoroutine(Walk(passengers[i], busPosition, i * 0.25f));
        }
    }

    IEnumerator Walk(Transform person, Vector3 target, float delay)
    {
        yield return new WaitForSeconds(delay);
        target.z = person.position.z;

        while (person != null && Vector3.Distance(person.position, target) > 0.15f)
        {
            person.position = Vector3.MoveTowards(person.position, target, walkSpeed * Time.deltaTime);
            yield return null;
        }
        if (person != null) person.gameObject.SetActive(false);
    }
}

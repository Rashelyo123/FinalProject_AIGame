using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Defender_AI_FSM : MonoBehaviour
{
    // Gun head rotation target
    public Transform gunHead;

    // Look-at damping speed
    public float dampingSpeed = 10f;

    // Target tag
    public string targetTag = "Enemy";

    // Shooting distance
    public float shootingDistance = 30f;

    [Header("Seek Animation")]
    public bool playAnimationClip = false;
    public float seekSpeed = 50f;
    public float rotateAngle = 70f;
    [Header("UI State Indicator")]
    public TextMeshProUGUI stateText;
    // Internal
    Transform target;
    Vector3 originalRotation;

    Weapon weapon;



    public enum AIState
    {
        Idle,
        Seeking,
        Attacking
    }

    public AIState currentState = AIState.Idle;

    void TransitionTo(AIState newState)
    {
        currentState = newState;
        if (stateText != null)
        {
            stateText.text = "State:" + currentState.ToString();
        }
    }

    IEnumerator Start()
    {
        originalRotation = gunHead.localRotation.eulerAngles;

        weapon = GetComponent<Weapon>();

        while (true)
        {
            target = FindClosestEnemy();

            if (target == null)
            {
                TransitionTo(AIState.Idle);
                weapon.canShoot = false;
            }
            else
            {
                float dist = Vector3.Distance(transform.position, target.position);

                if (dist <= shootingDistance)
                {
                    TransitionTo(AIState.Attacking);
                }
                else
                {
                    TransitionTo(AIState.Seeking);
                }
            }

            yield return new WaitForSeconds(0.25f);
        }
    }

    void Update()
    {
        if (stateText)
        {
            stateText.text = "State:" + currentState.ToString();
            switch (currentState)
            {
                case AIState.Idle:
                    StateIdle();
                    stateText.color = Color.yellow;
                    break;

                case AIState.Seeking:
                    StateSeeking();
                    stateText.color = Color.blue;
                    break;

                case AIState.Attacking:
                    StateAttacking();
                    stateText.color = Color.red;
                    break;
            }
        }
    }



    void StateIdle()
    {
        weapon.canShoot = false;

        if (playAnimationClip)
        {
            if (GetComponent<AnimationList>() && GetComponent<AnimationList>().actor)
            {
                GetComponent<AnimationList>().actor.CrossFade(GetComponent<AnimationList>().seekClip);
            }
        }
        else
        {
            gunHead.localRotation = Quaternion.Euler(
                originalRotation.x,
                Mathf.PingPong(Time.time * seekSpeed, rotateAngle * 2) - rotateAngle,
                1f
            );
        }
    }

    void StateSeeking()
    {
        weapon.canShoot = false;

        if (target)
            LookAtTarget();
    }

    void StateAttacking()
    {
        weapon.canShoot = true;

        if (target)
            LookAtTarget();
    }

    // Helper look-at function
    void LookAtTarget()
    {
        Vector3 lookPos = target.position - gunHead.position;
        lookPos.y = 0;
        Quaternion rot = Quaternion.LookRotation(lookPos);
        gunHead.rotation = Quaternion.Slerp(gunHead.rotation, rot, Time.deltaTime * dampingSpeed);
    }

    // Find closest enemy
    GameObject closest;
    Transform FindClosestEnemy()
    {
        GameObject[] gos = GameObject.FindGameObjectsWithTag(targetTag);
        if (gos.Length == 0) return null;

        float min = Mathf.Infinity;
        Vector3 pos = transform.position;

        foreach (GameObject go in gos)
        {
            float dist = (go.transform.position - pos).sqrMagnitude;
            if (dist < min)
            {
                closest = go;
                min = dist;
            }
        }

        return closest.transform;
    }
}

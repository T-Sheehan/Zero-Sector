using System.Collections.Generic;
using UnityEngine;

public class ChaserLeaderEnemy : ChaserEnemy
{
    [Header("Leader Formation")]
    [SerializeField] private float recruitmentRadius = 5f;
    [SerializeField] private int maxFollowers = 4;

    [SerializeField]
    private Vector2[] formationOffsets =
    {
        new Vector2(-0.4f, -0.5f),
        new Vector2(0.4f, -0.5f),
        new Vector2(-0.8f, -1f),
        new Vector2(0.8f, -1f)
    };

    private struct FormationMember
    {
        public ChaserEnemy follower;
        public Vector2 offset;

        public FormationMember(
            ChaserEnemy follower,
            Vector2 offset)
        {
            this.follower = follower;
            this.offset = offset;
        }
    }

    private readonly List<FormationMember> followers =
        new List<FormationMember>();

    private bool formationAssignedBySpawner;

    protected override void Start()
    {
        base.Start();

        if (!formationAssignedBySpawner)
            RecruitNearbyChasers();
    }

    public void BeginSpawnedFormation()
    {
        formationAssignedBySpawner = true;
    }

    public void AddSpawnedFollower(
        ChaserEnemy follower,
        Vector2 localOffset)
    {
        TryAddFollower(follower, localOffset);
    }

    private bool TryAddFollower(
        ChaserEnemy follower,
        Vector2 offset)
    {
        if (follower == null ||
            follower == this ||
            follower is ChaserLeaderEnemy ||
            follower.IsInFormation)
        {
            return false;
        }

        foreach (FormationMember member in followers)
        {
            if (member.follower == follower)
                return false;
        }

        follower.JoinFormation(this, offset);

        followers.Add(
            new FormationMember(follower, offset)
        );

        return true;
    }

    private void RecruitNearbyChasers()
    {
        if (formationOffsets == null)
            return;

        Collider2D[] nearbyColliders =
            Physics2D.OverlapCircleAll(
                transform.position,
                recruitmentRadius
            );

        int slot = 0;

        foreach (Collider2D collider in nearbyColliders)
        {
            if (followers.Count >= maxFollowers ||
                slot >= formationOffsets.Length)
            {
                break;
            }

            ChaserEnemy chaser =
                collider.GetComponentInParent<ChaserEnemy>();

            if (TryAddFollower(chaser, formationOffsets[slot]))
                slot++;
        }
    }

    protected override void Die()
    {
        foreach (FormationMember member in followers)
        {
            if (member.follower != null)
            {
                member.follower.OnFormationLeaderDestroyed(
                    transform.position
                );
            }
        }

        followers.Clear();

        base.Die();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            recruitmentRadius
        );

        Gizmos.color = Color.cyan;

        if (Application.isPlaying)
        {
            foreach (FormationMember member in followers)
            {
                if (member.follower != null)
                    DrawFormationSlot(member.offset);
            }
        }
        else if (formationOffsets != null)
        {
            foreach (Vector2 offset in formationOffsets)
                DrawFormationSlot(offset);
        }
    }

    private void DrawFormationSlot(Vector2 offset)
    {
        Gizmos.DrawWireSphere(
            transform.position +
            transform.TransformDirection(offset),
            0.1f
        );
    }
}
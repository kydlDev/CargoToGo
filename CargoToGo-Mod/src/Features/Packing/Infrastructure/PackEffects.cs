// PackEffects.cs - the dust, sound and break effect played when a cargo is packed.

using System;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Features.Packing.Infrastructure;

/// <summary>The effects of a pack, shown where the piece would have been placed.</summary>
internal static class PackEffects
{
    private const float EffectDistance = 2f;

    /// <summary>
    ///     Build dust + build sound (the piece's place effect) and the piece's own break effect, at the placement ghost
    ///     if there is one, otherwise just in front of the player.
    /// </summary>
    internal static void Play(Player p, Piece piece)
    {
        try
        {
            Vector3 pos = p.transform.position + p.transform.forward * EffectDistance;
            Quaternion rot = p.transform.rotation;
            GameObject ghost = Traverse.Create(p).Field("m_placementGhost").GetValue<GameObject>();
            if (ghost != null && ghost.activeInHierarchy)
            {
                pos = ghost.transform.position;
                rot = ghost.transform.rotation;
            }

            int n = 0;
            if (piece.m_placeEffect != null)
            {
                piece.m_placeEffect.Create(pos, rot);
                n++;
            }

            WearNTear wnt = piece.GetComponent<WearNTear>();
            if (wnt != null && wnt.m_destroyedEffect != null)
            {
                wnt.m_destroyedEffect.Create(pos, rot);
                n++;
            }

            ModLog.Verbose("Played " + n + " pack effect lists at " + pos);
        }
        catch (Exception e)
        {
            ModLog.Warn("Pack effects failed (cargo was still created): " + e.GetType().Name + ": " + e.Message);
        }
    }
}

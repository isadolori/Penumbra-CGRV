using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

public class InimigoNavMesh : MonoBehaviour
{
    UnityEngine.AI.NavMeshAgent agente;

    public Transform[] waypoints;
    private int waypointAtual;
    
    public enum TipoCaminho {
        loop,
        idaVolta,
        unico
    }
    public TipoCaminho tipoCaminho;

    void Start()
    {
        waypointAtual = 0;
        
        agente = GetComponent<NavMeshAgent>();
        agente.SetDestination(waypoints[waypointAtual].position);
    }

    // Update is called once per frame
    void Update()
    {
        Patrulha();
    }

    public void Patrulha()
    {
        if (agente.remainingDistance <= agente.stoppingDistance)
        {
            waypointAtual += 1;
        }

        if (waypointAtual >= waypoints.Length)
        {
            if (tipoCaminho == TipoCaminho.loop)
            {
                waypointAtual = 0;
            }
            else if (tipoCaminho == TipoCaminho.idaVolta)
            {
                System.Array.Reverse(waypoints);
                waypointAtual = 0;
            }
            else if (tipoCaminho == TipoCaminho.unico)
            {
                return;
            }
        }

        agente = GetComponent<NavMeshAgent>();
        agente.SetDestination(waypoints[waypointAtual].position);

    }
}

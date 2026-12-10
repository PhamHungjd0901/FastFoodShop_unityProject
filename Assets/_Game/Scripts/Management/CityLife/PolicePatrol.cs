using System.Collections;
using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class PolicePatrol:MonoBehaviour
    {
        public PoliceResponse police;public bool IsAtStop {get;private set;}public bool IsPatrolling=>routine!=null;
        Coroutine routine;
        void Update()
        {
            if(!police||!police.day||!police.day.ready)return;
            if(police.day.day<3){if(routine!=null)Suspend();return;}
            if(police.State==PoliceState.Idle&&routine==null)routine=StartCoroutine(Patrol());
        }
        IEnumerator Patrol()
        {
            var p=police;var y=p.parking.y;
            while(p.State==PoliceState.Idle)
            {
                IsAtStop=false;p.car.transform.position=p.parking;p.car.SetActive(true);p.driver.SetActive(true);p.officer.SetActive(false);p.SetCaseStatus("Cảnh sát đang tuần tra khu phố");
                var road=RoadPath.Build(new[]{p.parking,p.roadTurn,new Vector3(TownGrid.RoadX[2],y,TownGrid.RoadZ[1]),new Vector3(TownGrid.RoadX[2],y,TownGrid.RoadZ[2]),new Vector3(TownGrid.RoadX[1],y,TownGrid.RoadZ[2]),new Vector3(TownGrid.RoadX[1],y,TownGrid.RoadZ[1]),p.roadTurn,p.parking},0,5);
                yield return RoadPath.Drive(p.car.transform,road,p.driveSpeed);
                p.driver.SetActive(false);p.officer.SetActive(true);p.day.customers.EnsureNavigation();p.motor.Place(p.parking+Vector3.left*1.35f);IsAtStop=true;
                p.SetCaseStatus("Cảnh sát Minh: Có việc cần trình báo thì tới nói chuyện.");
                float elapsed=0;while(elapsed<20||CityLifeController.Current&&CityLifeController.Current.HoldOfficer&&elapsed<120){elapsed+=Time.deltaTime;yield return null;}
                IsAtStop=false;p.motor.Halt();p.motor.agent.enabled=false;p.officer.SetActive(false);
            }
            routine=null;
        }
        public void Suspend()
        {
            if(routine!=null)StopCoroutine(routine);routine=null;IsAtStop=false;
            if(!police)return;police.motor.Halt();police.motor.agent.enabled=false;police.officer.SetActive(false);police.driver.SetActive(false);police.car.SetActive(false);
        }
        void OnDisable(){Suspend();}
    }
}

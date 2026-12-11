using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace FastFoodPrototype
{
    public enum CustomerPhase { Entering, Ordering, WaitingAtCounter, WalkingToSeat, SittingDown, WaitingSeated, Angry, StandingUp, Collecting, Leaving, Eating, Drinking }

    public sealed class CustomerActor : MonoBehaviour
    {
        public CustomerDirector director;
        public NavMeshAgent agent;
        public TMPro.TextMeshPro label; // Retained for older scene/prefab references.
        public int slot;
        public bool arrived, leaving;
        public float patience;
        public bool OrderAccepted;
        public OrderTicket ticket;
        public StaffMember orderReceiver;
        public MenuOrder order = new MenuOrder();
        public CustomerAnimationDriver animationDriver;
        public CustomerSpeechBubble bubble;
        public CustomerPhase Phase { get; private set; }
        public float InitialPatience { get; private set; }
        public bool IsWaiting => arrived && !leaving;
        public bool IsSeated { get; private set; }
        public CustomerSeat Seat { get; private set; }
        public ServingTray DiningTray { get; internal set; }
        public bool TimerRunning { get; private set; }
        public bool Frightened {get;private set;}
        public float ServiceRating=>CustomerReputation.RatingForWait(waited,InitialPatience);
        public string ReviewText { get; private set; }
        Coroutine routine;
        bool reached, mealReady, saleRecorded;
        bool reviewed;float waited,cleanlinessSum,cleanlinessTime;
        Vector3 seatApproach;
        InteractiveDoor[] doors;

        public void Begin()
        {
            doors=FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None);
            InitialPatience = patience;
            Phase = CustomerPhase.Entering;
            routine = StartCoroutine(Visit());
        }

        void Update()
        {
            if(!leaving&&!saleRecorded)
            {
                var reputation=director?director.day.GetComponent<CustomerReputation>():null;
                if(reputation){cleanlinessSum+=reputation.Cleanliness*Time.deltaTime;cleanlinessTime+=Time.deltaTime;}
            }
            if (!TimerRunning || leaving) return;
            // A complete meal meeting its deadline wins before the timer advances.
            if (HasMealReady()) { mealReady = true; TimerRunning = false; return; }
            waited+=Mathf.Min(Time.deltaTime,patience);
            patience = Mathf.Max(0, patience - Time.deltaTime);
            if (patience <= 0) Expire();
        }

        IEnumerator Visit()
        {
            yield return Navigate(director.queues[slot]);
            if (!reached) { AbortNavigation(); yield break; }
            arrived = true;
            StopAgent();
            transform.rotation = Quaternion.LookRotation(Vector3.forward);
            Phase = CustomerPhase.Ordering;
            animationDriver.Play(animationDriver.motions.order);
            bubble.Set(CustomerSpeechBubble.Mood.Order, "Cho tôi " + order.Summary + " nhé!", patience, InitialPatience, false);
            Notify("Khách gọi " + order.Summary + " ở mâm " + (slot + 1));
            yield return new WaitForSeconds(animationDriver.motions.order.length);
            Phase = CustomerPhase.WaitingAtCounter;
            animationDriver.Play(animationDriver.motions.idle);
            TimerRunning = true;
            while (!OrderAccepted && RestaurantTasks.Current)
            {
                RefreshWaiting();
                yield return null;
            }
            if (!RestaurantTasks.Current) OrderAccepted = true;
            // Reserve a reachable chair exclusively. A full dining area falls
            // back to standing at the counter without blocking order service.
            if (!mealReady && director.TryReserveSeat(this, out var seat, out seatApproach))
            {
                Seat = seat;
                Phase = CustomerPhase.WalkingToSeat;
                yield return Navigate(seatApproach);
                if (reached && Seat && Seat.table) yield return Sit();
                else ReleaseSeat();
            }
            while (!mealReady && !HasMealReady())
            {
                RefreshWaiting();
                yield return null;
            }
            TimerRunning = false;
            if (IsSeated) yield return Stand(OrderTrayService.Current);
            if (!OrderTrayService.Current) ReleaseSeat();
            Phase = CustomerPhase.Collecting;
            bubble.Set(CustomerSpeechBubble.Mood.Happy, "Món xong rồi, tôi tới nhận nhé!", 0, 1, false);
            yield return Navigate(director.queues[slot]);
            if (!reached) { AbortNavigation(); yield break; }
            bool collected = MealService.Current ? MealService.Current.Collect(this) : director.day.burger.TakeOrder(slot);
            if (!collected) { AbortNavigation(); yield break; }
            saleRecorded = true;
            Review(true);
            director.day.RecordSale(MealService.Current ? order.Price : MenuPrices.Burger);
            if (RestaurantTasks.Current) RestaurantTasks.Current.Paid(this);
            leaving = true;
            bubble.Set(CustomerSpeechBubble.Mood.Happy, "Đã thanh toán · "+ReviewText, 0, 1, false);
            Notify("Cảm ơn! Đã thanh toán.");
            if (DiningTray)
            {
                director.ReleaseCounter(this);
                yield return DineWithTray();
                yield return Exit();
                yield break;
            }
            if(director.cookingMotions)
            {
                director.ReleaseCounter(this);
                if(director.TryReserveSeat(this,out var mealSeat,out seatApproach))
                {
                    Seat=mealSeat;Phase=CustomerPhase.WalkingToSeat;yield return Navigate(seatApproach);
                    if(reached&&Seat)yield return Sit();else ReleaseSeat();
                }
                animationDriver.Play(IsSeated?animationDriver.motions.seated:animationDriver.motions.idle);
                if(order.burger||order.fries)
                {
                    Phase=CustomerPhase.Eating;bubble.Set(CustomerSpeechBubble.Mood.Happy,"Đang dùng bữa",0,1,false);
                    yield return new WaitForSeconds(director.diningSeconds);
                }
                if(order.drink){Phase=CustomerPhase.Drinking;yield return new WaitForSeconds(3);}
                if(IsSeated)yield return Stand();ReleaseSeat();
            }
            yield return Exit();
        }

        IEnumerator DineWithTray()
        {
            float waitUntil = Time.time + 20;
            while (DiningTray && Time.time < waitUntil)
            {
                if (!Seat && director.TryReserveSeat(this, out var seat, out seatApproach, true)) Seat = seat;
                if (!Seat)
                {
                    Phase = CustomerPhase.Collecting;
                    StopAgent();
                    animationDriver.Play(animationDriver.motions.idle);
                    yield return new WaitForSeconds(1);
                    continue;
                }
                Phase = CustomerPhase.WalkingToSeat;
                yield return Navigate(seatApproach);
                if (!reached || !ServingSurface.TryDiningPlace(Seat, out var table, out var point))
                {
                    ReleaseSeat();
                    yield return new WaitForSeconds(.5f);
                    continue;
                }
                var tray = DiningTray;
                tray.SetDown(table, point, Seat.Facing);
                yield return Sit();
                if (order.burger || order.fries)
                {
                    Phase = CustomerPhase.Eating;
                    bubble.Set(CustomerSpeechBubble.Mood.Happy, "Đang dùng bữa", 0, 1, false);
                    yield return new WaitForSeconds(director.diningSeconds);
                }
                if (order.drink)
                {
                    Phase = CustomerPhase.Drinking;
                    yield return new WaitForSeconds(3);
                }
                if (IsSeated) yield return Stand();
                tray.FinishDining();
                DiningTray = null;
                ReleaseSeat();
                yield break;
            }
            // If every table is occupied, the guest can leave with their takeaway tray.
            ReleaseSeat();
        }

        bool HasMealReady()
        {
            if (!OrderAccepted || leaving || !director || !director.day) return false;
            if (!MealService.Current) return director.day.burger.orderBurgers[slot].activeSelf;
            var service = MealService.Current;
            return (!order.burger || service.Has(slot, MealKind.Burger))
                && (!order.fries || service.Has(slot, MealKind.Fries))
                && (!order.drink || service.Has(slot, MealKind.Drink));
        }

        void RefreshWaiting()
        {
            if(saleRecorded){bubble.Set(CustomerSpeechBubble.Mood.Happy,"Tới bàn dùng bữa",0,1,false);return;}
            bubble.Set(CustomerSpeechBubble.Mood.Waiting,
                (OrderAccepted ? "Đang chờ: " : "Xin nhận order: ") + order.Summary,
                patience, InitialPatience, true);
        }

        IEnumerator Navigate(Vector3 target)
        {
            reached = false;
            if (!agent || !agent.enabled || !agent.isOnNavMesh) yield break;
            agent.isStopped = false;
            animationDriver.Walk();
            if (!agent.SetDestination(target)) yield break;
            float elapsed = 0;bool doorWaiting=false;
            while (elapsed < 45)
            {
                if (!agent || !agent.enabled || !agent.isOnNavMesh) yield break;
                bool wait=InteractiveDoor.WaitForPassage(agent,doors);
                if(wait){agent.isStopped=true;agent.velocity=Vector3.zero;animationDriver.Play(animationDriver.motions.idle);}
                else if(doorWaiting){agent.isStopped=false;animationDriver.Walk();}
                doorWaiting=wait;
                elapsed += Time.deltaTime;
                if (!agent.pathPending)
                {
                    if (agent.pathStatus != NavMeshPathStatus.PathComplete) yield break;
                    if (agent.remainingDistance <= Mathf.Max(.20f, agent.stoppingDistance + .06f)) { reached = true; yield break; }
                }
                if (TimerRunning) RefreshWaiting();
                yield return null;
            }
        }

        IEnumerator Sit()
        {
            Phase = CustomerPhase.SittingDown;
            StopAgent(); agent.enabled = false;
            IsSeated = true;
            Vector3 from = transform.position, to = Seat.SittingPosition(animationDriver);
            animationDriver.Play(animationDriver.motions.sitDown);
            Quaternion rotation = transform.rotation;
            float duration = animationDriver.motions.sitDown.length;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float blend = Mathf.SmoothStep(0, 1, t / duration);
                transform.position = Vector3.Lerp(from, to, blend);
                transform.rotation = Quaternion.Slerp(rotation, Seat.Facing, blend);
                RefreshWaiting(); yield return null;
            }
            transform.SetPositionAndRotation(to, Seat.Facing);
            Phase = CustomerPhase.WaitingSeated;
            animationDriver.Play(animationDriver.motions.seated);
        }

        IEnumerator Stand(bool keepSeat = false)
        {
            Phase = CustomerPhase.StandingUp;
            animationDriver.Play(animationDriver.motions.standUp);
            Vector3 from = transform.position;
            float duration = animationDriver.motions.standUp.length;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                var position = Vector3.Lerp(from, seatApproach, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(duration * .65f, duration, t)));
                position.y = Mathf.Lerp(from.y, seatApproach.y, Mathf.SmoothStep(0, 1, t / duration));
                transform.position = position;
                yield return null;
            }
            transform.position = seatApproach;
            agent.enabled = true;
            if (NavMesh.SamplePosition(seatApproach, out var hit, 1, agent.areaMask)) agent.Warp(hit.position);
            IsSeated = false;
            if (!keepSeat) ReleaseSeat();
        }

        public void Expire()
        {
            if (leaving || saleRecorded) return;
            TimerRunning = false; patience = 0; leaving = true;
            director.day.missed++;
            Review(false);
            if (ticket && RestaurantTasks.Current) RestaurantTasks.Current.CancelTicket(ticket);
            orderReceiver = null;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(AngryExit());
        }

        IEnumerator AngryExit()
        {
            Phase = CustomerPhase.Angry;
            StopAgent();
            bubble.Set(CustomerSpeechBubble.Mood.Angry, "Làm lâu quá! Đánh giá 0%.", 0, 1, false);
            Notify("Khách mâm " + (slot + 1) + " bỏ đi: làm lâu · đánh giá 0%, uy tín quán giảm.");
            var clip = IsSeated ? animationDriver.motions.tableTap : animationDriver.motions.angryStanding;
            animationDriver.Play(clip);
            yield return new WaitForSeconds(clip.length);
            if (IsSeated) yield return Stand();
            ReleaseSeat();
            yield return Exit();
        }

        public void ScaredAway(string text)
        {
            if(Frightened||Phase==CustomerPhase.Leaving)return;
            Frightened=true;leaving=true;TimerRunning=false;
            if(!saleRecorded){director.day.missed++;Review(false);if(ticket&&RestaurantTasks.Current)RestaurantTasks.Current.CancelTicket(ticket);}
            orderReceiver=null;if(routine!=null)StopCoroutine(routine);
            if(bubble)bubble.Set(CustomerSpeechBubble.Mood.Angry,text,0,1,false);
            Notify("Khách rời quán vì bị Punk đe dọa · uy tín giảm.");routine=StartCoroutine(LeaveNormally());
        }
        public void Leave(string text)
        {
            if (leaving) return;
            leaving = true; TimerRunning = false;
            if (routine != null) StopCoroutine(routine);
            bubble.Set(CustomerSpeechBubble.Mood.Happy, text, 0, 1, false);
            routine = StartCoroutine(LeaveNormally());
        }
        IEnumerator LeaveNormally() { if (IsSeated) yield return Stand(); ReleaseSeat(); yield return Exit(); }

        IEnumerator Exit()
        {
            Phase = CustomerPhase.Leaving;
            // Chỉ ra bằng cổng chính: areaMask của khách bỏ khu nhân viên, nên đường về luôn qua phòng ăn ra cửa trước
            if (agent) agent.areaMask = CustomerDirector.CustomerAreaMask;
            yield return Navigate(director.entrance);
            if (director && slot >= 0 && slot < director.actors.Length && director.actors[slot] == this) director.actors[slot] = null;
            Destroy(gameObject);
        }
        void StopAgent() { if (agent && agent.enabled && agent.isOnNavMesh) { agent.isStopped = true; agent.ResetPath(); } }
        void ReleaseSeat() { if (Seat) Seat.Release(this); Seat = null; }
        void Notify(string text) { if (director && director.day && director.day.hud) director.day.hud.NotifyBackground(text); }
        void AbortNavigation() { if (!saleRecorded && !leaving) {director.day.missed++;Review(false);} Leave("Không tới được chỗ chờ, tôi xin phép rời quán."); }
        void Review(bool served)
        {
            if(reviewed)return;reviewed=true;var reputation=director.day.GetComponent<CustomerReputation>();
            ReviewText=served?"Hài lòng "+Mathf.RoundToInt(ServiceRating*100)+"%":"Làm lâu · hài lòng 0%";
            if(reputation)reputation.Review(waited,Mathf.Max(InitialPatience,patience),cleanlinessTime>0?cleanlinessSum/cleanlinessTime:reputation.Cleanliness,served);
        }
        public void RecordUnservedReview(){if(!saleRecorded)Review(false);}
        void OnDestroy()
        {
            ReleaseSeat();
            if (!DiningTray) return;
            if (DiningTray.IsOnTable) DiningTray.FinishDining();
            else if (OrderTrayService.Current) OrderTrayService.Current.ClearWashedTray(DiningTray);
        }
    }
}

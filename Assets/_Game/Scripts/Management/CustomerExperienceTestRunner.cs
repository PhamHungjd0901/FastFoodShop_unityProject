#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
namespace FastFoodPrototype.Editor
{
    public sealed class CustomerExperienceTestRunner : MonoBehaviour
    {
        public string Status = "Starting";
        public readonly List<string> checks = new List<string>();
        public CustomerActor observed;
        CustomerPhase previous;
        bool timedOut;
        ShopDay day;
        float previousScale;

        IEnumerator Start()
        {
            previousScale = Time.timeScale;
            Time.timeScale = 3;
            yield return null;
            day = ShopDay.Current;
            yield return Until(() => day && day.ready, 15, "Shop initialized");
            if (timedOut) yield break;
            day.shop.SetOpen(true);
            Check(day.customers.EnsureNavigation(), "Navigation reaches all three order positions");
            var customer = day.customers.Spawn(0);
            Check(customer, "Spawned a customer with existing NPC visual");
            if (!customer) { Finish(false); yield break; }
            observed = customer;
            Check(customer.InitialPatience >= 20 && customer.InitialPatience <= 50, "Random patience is within 20–50 seconds");
            yield return Until(() => customer && customer.Phase == CustomerPhase.Ordering, 45, "Customer walks to the order counter");
            if (timedOut) { Finish(false); yield break; }
            Check(customer.bubble.CurrentMood == CustomerSpeechBubble.Mood.Order, "Order speech bubble is visible");
            Check(RestaurantTasks.Current.ReceiveOrder(customer), "Existing order service prints a ticket");
            yield return Until(() => customer && customer.Phase == CustomerPhase.WaitingSeated, 45, "Customer reserves a chair and sits at a table");
            if (timedOut) { Finish(false); yield break; }
            Check(customer.Seat && customer.Seat.Occupant == customer && !customer.agent.enabled, "Seat is reserved and navigation is suspended while seated");
            Check(Mathf.Abs(customer.transform.position.y + customer.animationDriver.SeatedContactOffset - customer.Seat.Surface.y - customer.Seat.contactPadding) < .015f,
                "Seated body contact is aligned above the actual chair surface");
            var reserved = customer.Seat;
            float patience = customer.patience;
            yield return new WaitForSeconds(1.1f);
            Check(customer.patience < patience - .8f && customer.bubble.CurrentMood == CustomerSpeechBubble.Mood.Waiting, "Clock counts down while customer waits seated");
            Status = "Seated preview";
            Time.timeScale = 0;
            // Inspection pause; Resume() advances the actual integration check.
            yield return new WaitUntil(() => Time.timeScale > 0);
            int missed = day.missed, sales = day.sales;
            customer.patience = .2f;
            yield return Until(() => customer && customer.Phase == CustomerPhase.Angry, 5, "Timeout starts angry reaction");
            Check(customer && customer.animationDriver.CurrentClip == day.customers.customerMotions.tableTap, "Seated timeout plays one light table tap");
            Check(customer && customer.bubble.CurrentMood == CustomerSpeechBubble.Mood.Angry, "Angry face bubble appears");
            Check(day.missed == missed + 1 && day.sales == sales, "Timed out order is missed once, without revenue");
            Check(!customer.ticket || !RestaurantTasks.Current.tickets.Contains(customer.ticket), "Timeout cancels the pending order ticket");
            yield return new WaitForSeconds(.55f);
            Status = "Angry preview";
            Time.timeScale = 0;
            yield return new WaitUntil(() => Time.timeScale > 0);
            yield return Until(() => customer && customer.Phase == CustomerPhase.StandingUp, 6, "Angry customer stands up");
            yield return Until(() => !customer, 45, "Angry customer walks to the exit and is removed");
            Check(!reserved.Occupant && !day.customers.actors[0], "Exit frees both chair and order slot");

            customer = day.customers.Spawn(0);
            observed = customer;
            yield return Until(() => customer && customer.Phase == CustomerPhase.Ordering, 45, "Second customer reaches counter");
            if (timedOut) { Finish(false); yield break; }
            Check(RestaurantTasks.Current.ReceiveOrder(customer), "Second customer order is accepted");
            yield return Until(() => customer && customer.Phase == CustomerPhase.WaitingSeated, 45, "Second customer sits without a reservation leak");
            if (timedOut) { Finish(false); yield break; }
            customer.patience = 30;
            missed = day.missed; sales = day.sales;
            int money = day.shop.Money, price = customer.order.Price;
            var service = MealService.Current;
            if (customer.order.burger) day.burger.orderBurgers[0].SetActive(true);
            if (customer.order.fries) service.friesTrays[0].SetActive(true);
            if (customer.order.drink) service.drinkTrays[0].SetActive(true);
            yield return Until(() => !customer, 60, "Served customer stands, collects food and exits");
            Check(day.sales == sales + 1 && day.shop.Money == money + price && day.missed == missed, "Successful service records exactly one sale at the correct price");
            Check(!day.burger.orderBurgers[0].activeSelf && !service.friesTrays[0].activeSelf && !service.drinkTrays[0].activeSelf, "Collected food clears all order trays");
            Check(!day.customers.actors[0] && day.customers.seats.All(s => !s.Occupant), "Successful exit releases seat and slot");
            Finish(!checks.Any(c => c.StartsWith("FAIL")));
        }

        void Update()
        {
            if (observed && observed.Phase != previous)
            {
                previous = observed.Phase;
                Debug.Log("CUSTOMER_PHASE " + previous);
            }
        }
        public void Resume() { Time.timeScale = 3; Status = "Checking timeout and successful service"; }
        IEnumerator Until(Func<bool> predicate, float limit, string label)
        {
            timedOut = false;
            float elapsed = 0;
            while (!predicate() && elapsed < limit) { elapsed += Time.deltaTime; yield return null; }
            timedOut = !predicate(); Check(!timedOut, label);
        }
        void Check(bool pass, string description)
        {
            var entry = (pass ? "PASS " : "FAIL ") + description;
            checks.Add(entry); Debug.Log("CUSTOMER_TEST " + entry);
        }
        void Finish(bool pass)
        {
            Time.timeScale = previousScale;
            Status = pass ? "PASS" : "FAIL";
            string folder = Path.GetFullPath("Temp/CustomerExperiencePlaytest");
            Directory.CreateDirectory(folder);
            File.WriteAllLines(Path.Combine(folder, "results.txt"), checks);
            Debug.Log("CUSTOMER_TEST_RESULT " + Status + " " + folder);
        }
        void OnDestroy() { Time.timeScale = previousScale > 0 ? previousScale : 1; }
    }
}
#endif

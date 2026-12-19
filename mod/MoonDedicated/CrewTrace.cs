using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace MoonDedicated
{
    // Opt-in diagnostics (MOON_TRACE_CREW=1): log the host's crew decisions that game 1.1
    // added (capsules, deposits, custody, intake). Every hook calls the original and only
    // records arguments and results; nothing is changed. A hook that cannot be installed
    // is reported and skipped, so tracing can never block startup.
    internal static unsafe class CrewTrace
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate byte ApplyCanister(IntPtr self, int op, IntPtr c, IntPtr carrier, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void CanisterDenied(IntPtr self, int id, IntPtr holder, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Refusal(IntPtr self, IntPtr player, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate byte PlayerIdVec(IntPtr self, IntPtr player, int id, IntPtr v, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate byte PlayerIdVec2(IntPtr self, IntPtr player, int id, IntPtr a, IntPtr b, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate double KgPlayerId(IntPtr self, IntPtr player, int id, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate double KgPlayerIdVec(IntPtr self, IntPtr player, int id, IntPtr v, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate double KgPlayerIdVec2(IntPtr self, IntPtr player, int id, IntPtr a, IntPtr b, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate double KgPlayerKg(IntPtr self, IntPtr player, double kg, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate double Deliver(IntPtr self, IntPtr player, int id, double capacity, IntPtr reason, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate double VehicleDust(IntPtr self, IntPtr id, IntPtr player, double capacity, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Deny(IntPtr self, ulong crewmate, int id, IntPtr holder, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Intake(IntPtr self, int kind, ulong sender, IntPtr reader, byte host, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Custody(IntPtr self, ulong sender, IntPtr player, IntPtr reader, byte host, IntPtr mi);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Decide(IntPtr self, byte accepted, IntPtr mi);

        static readonly List<Delegate> keep = new List<Delegate>();
        static int upserts;

        static string S(IntPtr s) { try { return s == IntPtr.Zero ? "null" : Il2.ReadString(s); } catch { return "?"; } }
        static string V(IntPtr v) => v == IntPtr.Zero ? "null" : $"({((float*)v)[0]:0.0},{((float*)v)[1]:0.0},{((float*)v)[2]:0.0})";
        static void T(string m) => Log.Info("[trace] " + m);

        static void Try(string what, Func<Delegate> install)
        {
            try { keep.Add(install()); }
            catch (Exception e) { Log.Warn("[trace] hook " + what + " skipped: " + e.Message); }
        }

        public static void Install()
        {
            if (Environment.GetEnvironmentVariable("MOON_TRACE_CREW") != "1") return;
            var w = Game.KWorld; var c = Game.KCrew;

            ApplyCanister oApply = null;
            Try("ApplyCrewCanister", () => oApply = Hooks.Method(w, "ApplyCrewCanister", 3, (ApplyCanister)((self, op, can, carrier, mi) => {
                byte r = oApply(self, op, can, carrier, mi);
                if ((op & 0xFF) != 1 || r == 0 || (++upserts % 200) == 1)
                    T($"ApplyCrewCanister op={op & 0xFF} carrier={S(carrier)} -> {r} (upserts={upserts})");
                return r;
            })));
            CanisterDenied oDenied = null;
            Try("ApplyCrewCanisterDenied", () => oDenied = Hooks.Method(w, "ApplyCrewCanisterDenied", 2, (CanisterDenied)((self, id, holder, mi) => {
                T($"ApplyCrewCanisterDenied id={id} holder={S(holder)}"); oDenied(self, id, holder, mi);
            })));
            Refusal oRefusal = null;
            Try("CapsuleRefusal", () => oRefusal = Hooks.Method(w, "CapsuleRefusal", 1, (Refusal)((self, player, mi) => {
                var r = oRefusal(self, player, mi); T($"CapsuleRefusal player={S(player)} -> {S(r)}"); return r;
            })));
            PlayerIdVec oCarry = null;
            Try("CarryDustCanister", () => oCarry = Hooks.Method(w, "CarryDustCanister", 3, (PlayerIdVec)((self, p, id, v, mi) => {
                var r = oCarry(self, p, id, v, mi); T($"CarryDustCanister player={S(p)} id={id} at={V(v)} -> {r}"); return r;
            })));
            PlayerIdVec2 oCatch = null;
            Try("CatchFlyingCanister", () => oCatch = Hooks.Method(w, "CatchFlyingCanister", 4, (PlayerIdVec2)((self, p, id, a, b, mi) => {
                var r = oCatch(self, p, id, a, b, mi); T($"CatchFlyingCanister player={S(p)} id={id} -> {r}"); return r;
            })));
            KgPlayerId oCollectCarried = null;
            Try("CollectCarriedCanister", () => oCollectCarried = Hooks.Method(w, "CollectCarriedCanister", 2, (KgPlayerId)((self, p, id, mi) => {
                var r = oCollectCarried(self, p, id, mi); T($"CollectCarriedCanister player={S(p)} id={id} -> {r:0.###} kg"); return r;
            })));
            KgPlayerIdVec oCollectDust = null;
            Try("CollectDustCanister", () => oCollectDust = Hooks.Method(w, "CollectDustCanister", 3, (KgPlayerIdVec)((self, p, id, v, mi) => {
                var r = oCollectDust(self, p, id, v, mi); T($"CollectDustCanister player={S(p)} id={id} at={V(v)} -> {r:0.###} kg"); return r;
            })));
            KgPlayerIdVec2 oCollectFlying = null;
            Try("CollectFlyingCanister", () => oCollectFlying = Hooks.Method(w, "CollectFlyingCanister", 4, (KgPlayerIdVec2)((self, p, id, a, b, mi) => {
                var r = oCollectFlying(self, p, id, a, b, mi); T($"CollectFlyingCanister player={S(p)} id={id} -> {r:0.###} kg"); return r;
            })));
            KgPlayerKg oCrewDeposit = null;
            Try("CrewDeposit", () => oCrewDeposit = Hooks.Method(w, "CrewDeposit", 2, (KgPlayerKg)((self, p, kg, mi) => {
                var r = oCrewDeposit(self, p, kg, mi); T($"CrewDeposit player={S(p)} kg={kg:0.###} -> {r:0.###}"); return r;
            })));
            Deliver oDeliver = null;
            Try("DeliverCarriedCapsule", () => oDeliver = Hooks.Method(w, "DeliverCarriedCapsule", 4, (Deliver)((self, p, id, cap, reason, mi) => {
                var r = oDeliver(self, p, id, cap, reason, mi);
                T($"DeliverCarriedCapsule player={S(p)} id={id} capacity={cap:0.###} -> {r:0.###} reason={(reason == IntPtr.Zero ? "-" : S(*(IntPtr*)reason))}");
                return r;
            })));
            VehicleDust oVehicle = null;
            Try("DepositVehicleDust", () => oVehicle = Hooks.Method(w, "DepositVehicleDust", 3, (VehicleDust)((self, id, p, cap, mi) => {
                var r = oVehicle(self, id, p, cap, mi); T($"DepositVehicleDust storage={S(id)} player={S(p)} capacity={cap:0.###} -> {r:0.###}"); return r;
            })));

            Deny oDeny = null;
            Try("DenyCanister", () => oDeny = Hooks.Method(c, "DenyCanister", 3, (Deny)((self, mate, id, holder, mi) => {
                T($"DenyCanister crewmate={mate} id={id} holder={S(holder)}"); oDeny(self, mate, id, holder, mi);
            })));
            Intake oIntake = null;
            Try("HandleIntake", () => oIntake = Hooks.Method(c, "HandleIntake", 4, (Intake)((self, kind, sender, r, host, mi) => {
                T($"HandleIntake kind={kind & 0xFF} sender={sender} host={host}"); oIntake(self, kind, sender, r, host, mi);
            })));
            Custody oCustody = null;
            Try("HandleCustody", () => oCustody = Hooks.Method(c, "HandleCustody", 4, (Custody)((self, sender, p, r, host, mi) => {
                T($"HandleCustody sender={sender} player={S(p)} host={host}"); oCustody(self, sender, p, r, host, mi);
            })));
            Decide oDecide = null;
            Try("Decide", () => oDecide = Hooks.Method(c, "Decide", 1, (Decide)((self, accepted, mi) => {
                T($"Decide accepted={accepted}"); oDecide(self, accepted, mi);
            })));
            Log.Info("[trace] crew decision tracing enabled (" + keep.Count + " hooks)");
        }
    }
}

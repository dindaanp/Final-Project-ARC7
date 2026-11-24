namespace RobotArena
{
    // Tempat menyimpan difficulty antar ronde. Field static tetap ada
    // walau scene dimuat ulang (GameManager.Restart).
    //
    // - DDAManager (teman) MENULIS: DDAState.Difficulty = nilaiBaru;
    // - NpcDifficultyApplier (NPC) MEMBACA nilai ini saat ronde dimulai.
    //
    // Ronde 1 selalu mulai dari 0.5.
    public static class DDAState
    {
        public static float Difficulty = 0.5f;
    }
}
namespace Schedule_Generator .Models
{
    public class Room
    {
        public int Id { get; set; }
        public string Number { get; set; }
        public string Name { get; set; }
        public string RoomType { get; set; }
        public bool IsComputerRoom { get; set; }
        public bool IsSpecialized { get; set; }
        public string Notes { get; set; }
    }
}
using System;

class Program
{
    static void Main()
    {
        Console.WriteLine("Hello, what is your birth year?");
        int birthYear = int.Parse(Console.ReadLine());
        int age = GetAge(birthYear);
        Console.WriteLine($"You are {age} years old.");
    }

    static int GetAge(int birthYear)
    {
        return DateTime.Now.Year - birthYear;
    }
}

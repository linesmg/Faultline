using System.Runtime.ConstrainedExecution;

// its a test!!!

int health = 100;

health -= 30;
Console.WriteLine(health);

if (health >= 50 )
{
    Console.WriteLine("Okay!");
}
else if (health >= 1)
{
    Console.WriteLine("Critical!!");
}
else
{
    Console.WriteLine("Dead!");
}
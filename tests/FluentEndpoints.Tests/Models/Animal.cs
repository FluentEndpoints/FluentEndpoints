namespace FluentEndpoints.Tests.Models;

record Animal(string Name);

sealed record Dog(string Name, string Breed) : Animal(Name);

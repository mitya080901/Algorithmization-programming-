using System;
using System.Collections.Generic;

namespace VarianceDemo
{
    public abstract class Animal
    {
        public string Name { get; protected set; } = "Animal";
        public abstract void Speak();
        public virtual void Eat() => Console.WriteLine($"{Name} ест");
        public virtual void Sleep() => Console.WriteLine($"{Name} спит");
        public virtual void Move() => Console.WriteLine($"{Name} движется");
    }

    public class Mammal : Animal
    {
        public override void Speak() => Console.WriteLine("Млекопитающее издаёт звук");
        public void FeedMilk() => Console.WriteLine($"{Name} кормит молоком");
    }

    public class Dog : Mammal
    {
        public Dog() => Name = "Собака";
        public override void Speak() => Console.WriteLine("Гав-гав!");
        public void Fetch() => Console.WriteLine($"{Name} приносит палку");
        public void WagTail() => Console.WriteLine($"{Name} виляет хвостом");
        public void Guard() => Console.WriteLine($"{Name} охраняет дом");
        public void BarkAtStranger() => Console.WriteLine($"{Name} лает на чужого");
    }

    public class Puppy : Dog
    {
        public Puppy() => Name = "Щенок";
        public override void Speak() => Console.WriteLine("Тяф-тяф!");
        public void Play() => Console.WriteLine($"{Name} играет");
        public void ChewToy() => Console.WriteLine($"{Name} грызёт игрушку");
        public void RollOver() => Console.WriteLine($"{Name} перекатывается");
        public void BegForFood() => Console.WriteLine($"{Name} просит еду");
    }

    public class Cat : Mammal
    {
        public Cat() => Name = "Кошка";
        public override void Speak() => Console.WriteLine("Мяу!");
        public void Climb() => Console.WriteLine($"{Name} лезет на дерево");
        public void Purr() => Console.WriteLine($"{Name} мурлычет");
        public void KnockOver() => Console.WriteLine($"{Name} сбрасывает вещи");
        public void Hunt() => Console.WriteLine($"{Name} охотится");
    }

    public class Kitten : Cat
    {
        public Kitten() => Name = "Котёнок";
        public override void Speak() => Console.WriteLine("мяу-мяу...");
        public void ChaseTail() => Console.WriteLine($"{Name} гоняется за хвостом");
        public void HideInBox() => Console.WriteLine($"{Name} прячется в коробке");
        public void JumpHigh() => Console.WriteLine($"{Name} высоко прыгает");
        public void ScratchFurniture() => Console.WriteLine($"{Name} точит когти о диван");
    }

    public class Tiger : Cat
    {
        public Tiger() => Name = "Тигр";
        public override void Speak() => Console.WriteLine("Р-Р-РЫЫЫ!");
        public void Roar() => Console.WriteLine($"{Name} рычит");
        public void Stalk() => Console.WriteLine($"{Name} крадётся");
        public void Pounce() => Console.WriteLine($"{Name} прыгает на добычу");
    }

    public interface IProducer<out T>
    {
        T GetValue();
    }

    public interface IConsumer<in T>
    {
        void SetValue(T value);
    }

    public interface IProcessor<T> : IProducer<T>, IConsumer<T>
    {
    }

    public class PuppyProducer : IProducer<Puppy>
    {
        public Puppy GetValue() => new Puppy();
    }

    public class DogProducer : IProducer<Dog>
    {
        public Dog GetValue() => new Dog();
    }

    public class CatProducer : IProducer<Cat>
    {
        public Cat GetValue() => new Cat();
    }

    public class KittenProducer : IProducer<Kitten>
    {
        public Kitten GetValue() => new Kitten();
    }

    public class TigerProducer : IProducer<Tiger>
    {
        public Tiger GetValue() => new Tiger();
    }

    public class AnimalConsumer : IConsumer<Animal>
    {
        public void SetValue(Animal animal)
        {
            Console.WriteLine($"[AnimalConsumer] Получено животное: {animal.Name}");
            animal.Speak();
        }
    }

    public class MammalConsumer : IConsumer<Mammal>
    {
        public void SetValue(Mammal mammal)
        {
            Console.WriteLine($"[MammalConsumer] Получено млекопитающее: {mammal.Name}");
            mammal.FeedMilk();
        }
    }

    public class DogConsumer : IConsumer<Dog>
    {
        public void SetValue(Dog dog)
        {
            Console.WriteLine($"[DogConsumer] Получена собака: {dog.Name}");
            dog.Fetch();
            dog.Guard();
        }
    }

    public class CatConsumer : IConsumer<Cat>
    {
        public void SetValue(Cat cat)
        {
            Console.WriteLine($"[CatConsumer] Получена кошка: {cat.Name}");
            cat.Climb();
            cat.Purr();
        }
    }

    public class PuppyConsumer : IConsumer<Puppy>
    {
        public void SetValue(Puppy puppy)
        {
            Console.WriteLine($"[PuppyConsumer] Получен щенок: {puppy.Name}");
            puppy.Play();
            puppy.ChewToy();
        }
    }

    public class Program
    {
        static void Main()
        {
            Console.WriteLine("КОВАРИАНТНОСТЬ И КОНТРАВАРИАНТНОСТЬ В C#\n");

            IProducer<Puppy> puppyProducer = new PuppyProducer();
            IProducer<Dog> dogProducer = new DogProducer();
            IProducer<Cat> catProducer = new CatProducer();
            IProducer<Kitten> kittenProducer = new KittenProducer();
            IProducer<Tiger> tigerProducer = new TigerProducer();

            IProducer<Animal> animalFromPuppy = puppyProducer;
            IProducer<Animal> animalFromDog = dogProducer;
            IProducer<Animal> animalFromCat = catProducer;
            IProducer<Animal> animalFromKitten = kittenProducer;
            IProducer<Animal> animalFromTiger = tigerProducer;

            Console.WriteLine("1. Ковариантность (out T):");
            animalFromPuppy.GetValue().Speak();
            animalFromDog.GetValue().Speak();
            animalFromCat.GetValue().Speak();
            animalFromKitten.GetValue().Speak();
            animalFromTiger.GetValue().Speak();
            Console.WriteLine("   → IProducer<Puppy> → IProducer<Animal> работает\n");

            IConsumer<Animal> animalConsumer = new AnimalConsumer();
            IConsumer<Mammal> mammalConsumer = new MammalConsumer();
            IConsumer<Dog> dogConsumer = animalConsumer;
            IConsumer<Puppy> puppyConsumer = animalConsumer;
            IConsumer<Cat> catConsumer = animalConsumer;
            IConsumer<Tiger> tigerConsumer = animalConsumer;

            Console.WriteLine("2. Контравариантность (in T):");
            dogConsumer.SetValue(new Puppy());
            puppyConsumer.SetValue(new Puppy());
            catConsumer.SetValue(new Kitten());
            tigerConsumer.SetValue(new Tiger());
            Console.WriteLine("   → IConsumer<Animal> → IConsumer<Dog> работает\n");

            Console.WriteLine("3. Почему IProcessor<T> не может быть вариантным:");
            Console.WriteLine("   → Содержит GetValue() → требует out T (ковариантность)");
            Console.WriteLine("   → Содержит SetValue(T) → требует in T (контравариантность)");
            Console.WriteLine("   → Нельзя одновременно out и in в одном интерфейсе");
            Console.WriteLine("   → Нарушение безопасности типов:\n");
            Console.WriteLine("     Допустим: IProducer<Puppy> → IProcessor<Animal>");
            Console.WriteLine("     Тогда можно вызвать SetValue(new Cat()) → ошибка!");
            Console.WriteLine("     Или: IConsumer<Animal> → IProcessor<Puppy>");
            Console.WriteLine("     Тогда GetValue() может вернуть Cat вместо Puppy\n");

            Console.WriteLine(new string('=', 60));
            Console.WriteLine("ВЫВОД:");
            Console.WriteLine("   • IProducer<out T>  → ковариантный   (T только возвращается)");
            Console.WriteLine("   • IConsumer<in T>   → контравариантный (T только принимается)");
            Console.WriteLine("   • IProcessor<T>     → НЕЛЬЗЯ сделать вариантным");
            Console.WriteLine("                           (T используется и как вход, и как выход)");
            Console.WriteLine(new string('=', 60));
        }
    }
}
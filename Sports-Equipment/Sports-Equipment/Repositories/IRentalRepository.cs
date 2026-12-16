using System;
using System.Collections.Generic;
using Sports_Equipment.Entities;

namespace Sports_Equipment.Repositories
{
    public interface IRentalRepository
    {
        IEnumerable<Rental> ReadRentals();
        IEnumerable<Rental> ReadRentalsForReports();
        void CreateRental(Rental rental);
        decimal ReturnRental(int id, DateTime returnDate);
        void DeleteRental(int id);
    }
}

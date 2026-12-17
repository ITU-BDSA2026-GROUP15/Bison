

namespace Bison.Core.Models;



//an obervationLike is linked to a person(with a userId) and an Observation.

public class ObservationLike 
{
     // Foreign key to the observation that was liked.
    public int ObservationId{get;set;}

    // Navigation property that EF Core can use to load the observation.
    public Observation Observation{get;set;}=null!;

    // ID of the user who gave the like.
    public string UserId {get;set;}=string.Empty;
}
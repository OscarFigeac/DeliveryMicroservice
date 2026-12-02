Database and Relationships: 

Identity Services (identity.db)
	Users (1): Id (PK), Username (Unique), HashedPassword, SecretKey, Is2faEnabled, Role (Dispatcher | Driver | Admin)
	PartnerApiKeys (Many): Id (PK), HashedKey, PartnerName, IsRevoked, ExpiresAt, UserId (FK -> Users.Id)

Fleet Services (fleet.db)
	Depots (1): Id (PK), Name, City, Code (Unique)
	Vehicles (Many): Id (PK), CarReg (Unique), MaxLoadKg, Status (Available | InTransit | OutOfService), DepotId (FK -> Depots.Id)

Shipment Services (shipment.db)
	Orders (1): Id (PK), TrackingCode (Unique), RecipientName, DestinationAddress, WeightKg, Status (Pending | Assigned | Delivered), 
				AssignedVehicleId (Logical FK -> FleetService)
	Checkpoints (Many): Id (PK), Location, StatusNote, Timestamp, OrderId (FK -> Orders.Id)


Add postman routes for each service?

Might have to change comparison symbols to is and is not, since we're not simply comparing numbers
https://www.reddit.com/r/csharp/comments/ii6v8p/is_there_a_technical_difference_between_and_is/

https://figeacoscar63-9362198.postman.co/workspace/Oscar-Figeac's-Workspace~02a1cf97-2d1d-4697-89a0-46469ad4d8e7/collection/50165158-0273913e-43b1-4d7d-ab41-c5737c9859c7?action=share&source=copy-link&creator=50165158

using Core.Entidade;
using Core.Repository;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace Infra.Repository
{
    public class JogoRepository : IJogoRepository
    {
        private readonly IMongoCollection<Jogo> _jogos;
        private readonly IMongoCollection<Contador> _contadores;

        static JogoRepository()
        {
            if (!BsonClassMap.IsClassMapRegistered(typeof(BaseEntity)))
            {
                BsonClassMap.RegisterClassMap<BaseEntity>(cm =>
                {
                    cm.AutoMap();
                    cm.SetIdMember(cm.GetMemberMap(x => x.Id));
                });
            }

            if (BsonClassMap.IsClassMapRegistered(typeof(Jogo)))
                return;

            BsonClassMap.RegisterClassMap<Jogo>(cm =>
            {
                cm.AutoMap();
                cm.GetMemberMap(x => x.Preco)
                    .SetSerializer(new DecimalSerializer(BsonType.Decimal128));
            });
        }

        public JogoRepository(IMongoDatabase database, string collectionName)
        {
            _jogos = database.GetCollection<Jogo>(collectionName);
            _contadores = database.GetCollection<Contador>("contadores");
        }

        public void Add(Jogo entity)
        {
            var contador = _contadores.FindOneAndUpdate(
                c => c.Id == _jogos.CollectionNamespace.CollectionName,
                Builders<Contador>.Update.Inc(c => c.Valor, 1),
                new FindOneAndUpdateOptions<Contador>
                {
                    IsUpsert = true,
                    ReturnDocument = ReturnDocument.After
                });

            entity.Id = contador.Valor;
            _jogos.InsertOne(entity);
        }

        public async Task<List<Jogo>> GetAll()
        {
            return await _jogos.Find(jogo => jogo.Ativo).ToListAsync();
        }

        public async Task<Jogo?> GetById(int id)
        {
            return await _jogos.Find(jogo => jogo.Id == id && jogo.Ativo).FirstOrDefaultAsync();
        }

        public void Update(Jogo entity)
        {
            _jogos.ReplaceOne(jogo => jogo.Id == entity.Id, entity);
        }

        public async Task SeedIfEmptyAsync()
        {
            if (await _jogos.CountDocumentsAsync(Builders<Jogo>.Filter.Empty) > 0)
                return;

            Add(new Jogo { Nome = "GTA 6", Preco = 1000m });
            Add(new Jogo { Nome = "Valorant", Preco = 149m });
        }

        private sealed class Contador
        {
            [BsonId]
            public string Id { get; set; } = string.Empty;

            public int Valor { get; set; }
        }
    }
}

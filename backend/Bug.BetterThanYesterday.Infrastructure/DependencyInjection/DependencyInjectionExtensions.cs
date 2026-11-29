using Bug.BetterThanYesterday.Domain.Commons;
using Bug.BetterThanYesterday.Domain.CheckIns;
using Bug.BetterThanYesterday.Domain.CheckIns.Entities;
using Bug.BetterThanYesterday.Domain.Penalties;
using Bug.BetterThanYesterday.Domain.Penalties.Entities;
using Bug.BetterThanYesterday.Domain.Habits;
using Bug.BetterThanYesterday.Domain.Habits.Entities;
using Bug.BetterThanYesterday.Domain.ChallengeMembers;
using Bug.BetterThanYesterday.Domain.ChallengeMembers.Entities;
using Bug.BetterThanYesterday.Domain.Challenges;
using Bug.BetterThanYesterday.Domain.Challenges.Entities;
using Bug.BetterThanYesterday.Domain.Reports;
using Bug.BetterThanYesterday.Domain.Reports.Entities;
using Bug.BetterThanYesterday.Domain.Ledger;
using Bug.BetterThanYesterday.Domain.Ledger.Entities;
using Bug.BetterThanYesterday.Domain.Notifications;
using Bug.BetterThanYesterday.Domain.Notifications.Entities;
using Bug.BetterThanYesterday.Domain.Payments;
using Bug.BetterThanYesterday.Infrastructure.Payments;
using Bug.BetterThanYesterday.Infrastructure.Persistence.Reports;
using Bug.BetterThanYesterday.Infrastructure.Persistence.Ledger;
using Bug.BetterThanYesterday.Infrastructure.Persistence.Notifications;
using Bug.BetterThanYesterday.Infrastructure.Persistence.Payments;
using Bug.BetterThanYesterday.Domain.Users;
using Bug.BetterThanYesterday.Domain.Users.Entities;
using Bug.BetterThanYesterday.Domain.Uploads;
using Bug.BetterThanYesterday.Infrastructure.Persistence.CheckIns;
using Bug.BetterThanYesterday.Infrastructure.Persistence.Penalties;
using Bug.BetterThanYesterday.Infrastructure.Persistence.Commons;
using Bug.BetterThanYesterday.Infrastructure.Persistence.Habits;
using Bug.BetterThanYesterday.Infrastructure.Persistence.ChallengeMembers;
using Bug.BetterThanYesterday.Infrastructure.Persistence.Challenges;
using Bug.BetterThanYesterday.Infrastructure.Persistence.Users;
using Bug.BetterThanYesterday.Infrastructure.S3;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace Bug.BetterThanYesterday.Infrastructure.DependencyInjection;

public static class DependencyInjectionExtensions
{
	public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
	{
		services.AddDocumentMappers();
		services.AddRepositories();
		services.AddMongoCollections();
		services.AddScoped<IPresignedUploadUrlGenerator, S3PresignedUploadUrlGenerator>();
		return services;
	}

	public static IServiceCollection AddDocumentMappers(this IServiceCollection services)
	{
		services.AddScoped<IDocumentMapper<Penalty, PenaltyDocument>, PenaltyMapper>();
		services.AddScoped<IDocumentMapper<CheckIn, CheckInDocument>, CheckInMapper>();
		services.AddScoped<IDocumentMapper<Habit, HabitDocument>, HabitMapper>();
		services.AddScoped<IDocumentMapper<Challenge, ChallengeDocument>, ChallengeMapper>();
		services.AddScoped<IDocumentMapper<ChallengeMember, ChallengeMemberDocument>, ChallengeMemberMapper>();
		services.AddScoped<IDocumentMapper<User, UserDocument>, UserMapper>();
		services.AddScoped<IDocumentMapper<CheckInReport, CheckInReportDocument>, CheckInReportMapper>();
		services.AddScoped<IDocumentMapper<LedgerEntry, LedgerEntryDocument>, LedgerEntryMapper>();
		services.AddScoped<IDocumentMapper<UserNotification, UserNotificationDocument>, UserNotificationMapper>();
		return services;
	}

	public static IServiceCollection AddRepositories(this IServiceCollection services)
	{
		services.AddScoped<IPenaltyRepository, PenaltyRepository>();
		services.AddScoped<IRepository<Penalty>>(sp => sp.GetRequiredService<IPenaltyRepository>());

		services.AddScoped<ICheckInRepository, CheckInRepository>();
		services.AddScoped<IRepository<CheckIn>>(sp => sp.GetRequiredService<ICheckInRepository>());
		services.AddScoped<IRepository<CheckIn>, Repository<CheckIn, CheckInDocument>>();
		
		services.AddScoped<IHabitRepository, HabitRepository>();
		services.AddScoped<IRepository<Habit>>(sp => sp.GetRequiredService<IHabitRepository>());
		services.AddScoped<IRepository<Habit>, Repository<Habit, HabitDocument>>();

		services.AddScoped<IChallengeRepository, ChallengeRepository>();
		services.AddScoped<IRepository<Challenge>>(sp => sp.GetRequiredService<IChallengeRepository>());
		services.AddScoped<IRepository<Challenge>, Repository<Challenge, ChallengeDocument>>();

		services.AddScoped<IChallengeMemberRepository, ChallengeMemberRepository>();
		services.AddScoped<IRepository<ChallengeMember>>(sp => sp.GetRequiredService<IChallengeMemberRepository>());
		services.AddScoped<IRepository<ChallengeMember>, Repository<ChallengeMember, ChallengeMemberDocument>>();

		services.AddScoped<IUserRepository, UserRepository>();
		services.AddScoped<IRepository<User>>(sp => sp.GetRequiredService<IUserRepository>());
		services.AddScoped<IRepository<User>, Repository<User, UserDocument>>();

		services.AddScoped<ICheckInReportRepository, CheckInReportRepository>();
		services.AddScoped<IRepository<CheckInReport>>(sp => sp.GetRequiredService<ICheckInReportRepository>());

		services.AddScoped<ILedgerRepository, LedgerEntryRepository>();
		services.AddScoped<IRepository<LedgerEntry>>(sp => sp.GetRequiredService<ILedgerRepository>());

		services.AddScoped<IUserNotificationRepository, UserNotificationRepository>();
		services.AddScoped<IRepository<UserNotification>>(sp => sp.GetRequiredService<IUserNotificationRepository>());

		services.AddScoped<IPixWebhookEventRepository, PixWebhookEventRepository>();

		return services;
	}

	public static IServiceCollection AddPixGateway(this IServiceCollection services, bool useDevGateway)
	{
		services.AddSingleton(_ => AsaasConfig.FromEnvironment());
		services.AddSingleton<IPixWebhookTokenValidator, AsaasWebhookTokenValidator>();

		if (useDevGateway)
		{
			services.AddScoped<IPixGateway, DevPixGateway>();
			return services;
		}

		services.AddHttpClient<IPixGateway, AsaasPixGateway>(client =>
			client.DefaultRequestHeaders.UserAgent.ParseAdd("BetterThanYesterday/1.0"));

		return services;
	}

	public static IServiceCollection AddMongoCollections(this IServiceCollection services)
	{
		services.AddScoped(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<PenaltyDocument>("penalties"));
		services.AddScoped(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<CheckInDocument>("checkins"));
		services.AddScoped(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<HabitDocument>("habits"));
		services.AddScoped(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<ChallengeDocument>("challenges"));
		services.AddScoped(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<ChallengeMemberDocument>("challenge_members"));
		services.AddScoped(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<UserDocument>("users"));
		services.AddScoped(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<CheckInReportDocument>("checkin_reports"));
		services.AddScoped(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<LedgerEntryDocument>("ledger_entries"));
		services.AddScoped(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<UserNotificationDocument>("notifications"));
		services.AddScoped(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<PixWebhookEventDocument>("pix_webhook_events"));

		return services;
	}
}
